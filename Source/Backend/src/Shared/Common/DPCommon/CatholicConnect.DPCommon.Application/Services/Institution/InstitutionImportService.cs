namespace CatholicConnect.DPCommon.Application.Services.Institution
{
    /// <summary>
    /// Business-logic implementation of IInstitutionImportService for the DPCommon library (the Institutions import of the Diocese portal, decision IN28).
    /// Service Responsibility:
    /// - Builds the template, reads the uploaded workbook in memory, checks the shape of every row in code and the rest in the database (owner, parish, type, duplicates,
    ///   similar names), saves the rows without an error, and owns the ResultArgs answers and the logging. The diocese and the user are the signed-in user's.
    /// </summary>
    public class InstitutionImportService(IInstitutionImportRepository repository, IInstitutionRepository institutionRepository, IExcelWorkbookService excel, UserContextData userContext, ILogger<InstitutionImportService> logger): IInstitutionImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: InstitutionImportController.GetInstitutionTemplate() -> InstitutionImportService.GetImportTemplateAsync() -> IInstitutionRepository.GetOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Institutions worksheet with the headings, the Type List and Parish List worksheets and the Instructions.
        /// Repository Interaction: Calls IInstitutionRepository.GetOptionsAsync() for the lists.
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the workbook.</returns>
        public async Task<ResultArgs> GetImportTemplateAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var options = await institutionRepository.GetOptionsAsync();
                    List<IReadOnlyList<string?>> typeRows = [[InstitutionImportContent.TypeListHeading]];
                    typeRows.AddRange(options.Types.Select(type => (IReadOnlyList<string?>)[type.Name]));
                    List<IReadOnlyList<string?>> parishRows = [InstitutionImportContent.ParishListHeadings];
                    parishRows.AddRange(options.Parishes.Select(parish => (IReadOnlyList<string?>)[parish.Name, parish.Detail]));
                    byte[] content = excel.CreateWorkbook(
                    [
                        new ExcelSheetData
                        {
                            Name = InstitutionImportLimits.InstitutionsSheetName,
                            Rows = [InstitutionImportLimits.Headings],
                            BoldFirstRow = true,
                            DateColumns = InstitutionImportLimits.DateColumns,
                            DateRows = InstitutionImportLimits.MaxDataRows,
                            DateFormat = InstitutionImportLimits.DateNumberFormat,
                            ColumnWidths = InstitutionImportLimits.ColumnWidths
                        },
                        new ExcelSheetData { Name = InstitutionImportLimits.TypesSheetName, Rows = typeRows, BoldFirstRow = true, ColumnWidths = [40] },
                        new ExcelSheetData { Name = InstitutionImportLimits.ParishesSheetName, Rows = parishRows, BoldFirstRow = true, ColumnWidths = [48, 48] },
                        new ExcelSheetData { Name = InstitutionImportLimits.InstructionsSheetName, Rows = InstitutionImportContent.Instructions, BoldFirstRow = true, ColumnWidths = [140] }
                    ]);
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = InstitutionImportLimits.ContentType, FileName = InstitutionImportLimits.TemplateFileName };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.InstitutionImportTemplateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads a workbook and checks every row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The shared first half of the check and the confirm.
        /// Request Flow: InstitutionImportService.ValidateImportAsync() / CommitImportAsync() -> InstitutionImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IInstitutionImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks the shape of every row (required name, type and owner,
        /// lengths, dates, e-mail); the database checks the owner, parish, type, recognition date, Admin names, duplicate names (errors) and similar names (warnings).
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; only rows without a shape error are sent to the database.
        /// Repository Interaction: Calls IInstitutionImportRepository.CheckRowsAsync().
        /// Response Details: An InstitutionImportAnalysis: a refusal of the file, or the rows with their check.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        public async Task<InstitutionImportAnalysis> AnalyzeImportAsync(InstitutionImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var analysis = new InstitutionImportAnalysis();
            if (input.File is null)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileRequired;
                return analysis;
            }

            if (input.File.Length == 0)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileEmpty;
                return analysis;
            }

            if (input.File.Length > InstitutionImportLimits.MaxFileBytes)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileTooLarge;
                return analysis;
            }

            if (!input.File.FileName.EndsWith(InstitutionImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileType;
                return analysis;
            }

            using var buffer = new MemoryStream();
            await using (var upload = input.File.OpenReadStream())
            {
                await upload.CopyToAsync(buffer);
            }

            byte[] bytes = buffer.ToArray();
            if (bytes is not [InstitutionImportLimits.ZipFirstByte, InstitutionImportLimits.ZipSecondByte, ..])
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileType;
                return analysis;
            }

            buffer.Position = 0;
            var sheet = new ExcelSheetContent();
            try
            {
                sheet = excel.ReadFirstSheet(buffer, InstitutionImportLimits.MaxSheetRows, InstitutionImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileInvalid;
                return analysis;
            }

            for (int column = 0; column < InstitutionImportLimits.ColumnCount; column++)
            {
                string heading = sheet.Rows.Count > 0 && sheet.Rows[0].Count > column ? sheet.Rows[0][column]?.Trim() ?? string.Empty : string.Empty;
                if (!string.Equals(heading, InstitutionImportLimits.Headings[column], StringComparison.OrdinalIgnoreCase))
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = string.Format(CultureInfo.InvariantCulture, DPCommonMessages.ImportHeadingWrong, (char)('A' + column), InstitutionImportLimits.Headings[column]);
                    return analysis;
                }
            }

            if (sheet.HasMoreRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportTooManyRows;
                return analysis;
            }

            string[] columnNames = [.. InstitutionImportLimits.Headings.Select(heading => heading.TrimEnd(' ', '*'))];
            var allRows = new List<InstitutionImportRowDTO>();
            var usable = new List<InstitutionImportRowDTO>();
            var messages = new List<InstitutionImportMessageResult>();
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string[] texts = new string[InstitutionImportLimits.ColumnCount];
                for (int column = 0; column < InstitutionImportLimits.ColumnCount; column++)
                {
                    texts[column] = column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                if (texts.All(text => text.Length == 0))
                {
                    continue;
                }

                if (allRows.Count == InstitutionImportLimits.MaxDataRows)
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = DPCommonMessages.ImportTooManyRows;
                    return analysis;
                }

                int rowNumber = rowIndex + 1;
                int messagesBefore = messages.Count;

                // Name (required), Code, Type (required), Owned By (required).
                if (texts[0].Length == 0)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[0], Message = DPCommonMessages.InstitutionNameRequired });
                }
                else if (texts[0].Length > InstitutionRegisterLimits.NameMaxLength)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[0], Message = DPCommonMessages.InstitutionNameTooLong });
                }

                if (texts[1].Length > InstitutionRegisterLimits.CodeMaxLength)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[1], Message = DPCommonMessages.InstitutionCodeTooLong });
                }

                if (texts[2].Length == 0)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[2], Message = DPCommonMessages.InstitutionTypeRequired });
                }

                if (texts[3].Length == 0)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[3], Message = DPCommonMessages.ImportOwnedByRequired });
                }

                // Established On and Catholic Recognition On: yyyy-MM-dd when given.
                var establishedOn = texts[5].Length == 0 ? null : ConversionHelper.ToDateOnlyNull(texts[5], InstitutionImportLimits.DateFormat);
                if (texts[5].Length > 0 && establishedOn is null)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[5], Message = DPCommonMessages.ImportDateInvalid });
                }

                var recognitionOn = texts[6].Length == 0 ? null : ConversionHelper.ToDateOnlyNull(texts[6], InstitutionImportLimits.DateFormat);
                if (texts[6].Length > 0 && recognitionOn is null)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[6], Message = DPCommonMessages.ImportDateInvalid });
                }

                // The first Admin: names fit their columns, the e-mail is an e-mail.
                if (texts[7].Length > InstitutionRegisterLimits.PersonNameMaxLength || texts[8].Length > InstitutionRegisterLimits.PersonNameMaxLength)
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[texts[7].Length > InstitutionRegisterLimits.PersonNameMaxLength ? 7 : 8], Message = DPCommonMessages.InstitutionAdminNameTooLong });
                }

                if (texts[9].Length > 0 && (texts[9].Length > InstitutionRegisterLimits.EmailMaxLength || !new EmailAddressAttribute().IsValid(texts[9])))
                {
                    messages.Add(new InstitutionImportMessageResult { RowNumber = rowNumber, Column = columnNames[9], Message = DPCommonMessages.EmailInvalid });
                }

                var row = new InstitutionImportRowDTO
                {
                    RowNumber = rowNumber,
                    Name = texts[0],
                    Code = texts[1].Length == 0 ? null : texts[1],
                    TypeName = texts[2],
                    OwnedBy = texts[3],
                    ParishName = texts[4].Length == 0 ? null : texts[4],
                    EstablishedOn = establishedOn?.ToString(InstitutionImportLimits.DateFormat, CultureInfo.InvariantCulture),
                    RecognitionOn = recognitionOn?.ToString(InstitutionImportLimits.DateFormat, CultureInfo.InvariantCulture),
                    AdminFirstName = texts[7].Length == 0 ? null : texts[7],
                    AdminLastName = texts[8].Length == 0 ? null : texts[8],
                    AdminEmail = texts[9].Length == 0 ? null : texts[9]
                };
                allRows.Add(row);
                if (messages.Count == messagesBefore)
                {
                    usable.Add(row);
                }
            }

            if (allRows.Count == 0)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportNoRows;
                return analysis;
            }

            if (usable.Count > 0)
            {
                foreach (var finding in await repository.CheckRowsAsync(usable))
                {
                    var (column, message) = (InstitutionImportCode)finding.ResultCode switch
                    {
                        InstitutionImportCode.OwnerInvalid => (columnNames[3], DPCommonMessages.InstitutionOwnerInvalid),
                        InstitutionImportCode.ParishUnknown => (columnNames[4], DPCommonMessages.ImportParishUnknown),
                        InstitutionImportCode.TypeUnknown => (columnNames[2], DPCommonMessages.ImportTypeUnknown),
                        InstitutionImportCode.RecognitionMissing => (columnNames[6], DPCommonMessages.InstitutionRecognitionRequired),
                        InstitutionImportCode.AdminNameMissing => (columnNames[7], DPCommonMessages.InstitutionAdminNameRequired),
                        InstitutionImportCode.NameExists => (columnNames[0], DPCommonMessages.InstitutionNameExists),
                        InstitutionImportCode.SimilarName => (columnNames[0], DPCommonMessages.ImportSimilarName),
                        _ => (string.Empty, ErrorMessages.InternalServerError)
                    };
                    messages.Add(new InstitutionImportMessageResult { RowNumber = finding.RowNumber, Column = column, Message = message, IsWarning = finding.Severity == (byte)InstitutionImportSeverity.Warning });
                }
            }

            var errorRows = messages.Where(message => !message.IsWarning).Select(message => message.RowNumber).ToHashSet();
            var warningRows = messages.Where(message => message.IsWarning && !errorRows.Contains(message.RowNumber)).Select(message => message.RowNumber).ToHashSet();
            var ordered = messages.OrderBy(message => message.RowNumber).ThenBy(message => message.IsWarning).ToList();
            if (ordered.Count > InstitutionImportLimits.MaxListedMessages)
            {
                ordered = [.. ordered.Take(InstitutionImportLimits.MaxListedMessages), new InstitutionImportMessageResult { Message = DPCommonMessages.ImportMessagesCapped }];
            }

            analysis.Rows = usable;
            analysis.Validation = new InstitutionImportValidationResult
            {
                TotalRows = allRows.Count,
                ValidRows = allRows.Count - errorRows.Count,
                ErrorRows = errorRows.Count,
                WarningRows = warningRows.Count,
                Rows = [.. allRows.Select(row => new InstitutionImportRowResult { RowNumber = row.RowNumber, Name = row.Name, TypeName = row.TypeName, OwnedBy = row.OwnedBy, IsValid = !errorRows.Contains(row.RowNumber), HasWarning = warningRows.Contains(row.RowNumber) })],
                Messages = ordered
            };
            return analysis;
        }

        /// <summary>
        /// Checks a workbook and reports the errors and warnings per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check step of the import page (step 3).
        /// Request Flow: InstitutionImportController.ValidateInstitutionImport() -> InstitutionImportService.ValidateImportAsync() -> InstitutionImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with an InstitutionImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest;
        /// UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the check.</returns>
        public async Task<ResultArgs> ValidateImportAsync(InstitutionImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var analysis = await AnalyzeImportAsync(input);
                    if (analysis.FileStatusCode != 0)
                    {
                        result.StatusCode = analysis.FileStatusCode;
                        result.StatusMessage = analysis.FileStatusMessage;
                    }
                    else
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = analysis.Validation.ErrorRows == 0 ? DPCommonMessages.ImportValidated : DPCommonMessages.ImportValidatedWithErrors;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.InstitutionImportValidateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks a workbook again and saves every row without an error.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step of the import page (step 4).
        /// Request Flow: InstitutionImportController.CommitInstitutionImport() -> InstitutionImportService.CommitImportAsync() -> InstitutionImportService.AnalyzeImportAsync() and IInstitutionImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the check step, repeated on the file that is sent (the client is not trusted to have checked it); the procedure re-checks
        /// the database at the moment of saving.
        /// Business Logic: Rows with an error are skipped; the others are saved in one transaction with their starter job roles and Admin rows (decision IN28).
        /// Repository Interaction: Calls IInstitutionImportRepository.CommitRowsAsync().
        /// Response Details: Created with "Imported Successfully." and the imported and skipped counts; UnprocessableEntity with the check when no row can be saved;
        /// BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CommitImportAsync(InstitutionImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var analysis = await AnalyzeImportAsync(input);
                    if (analysis.FileStatusCode != 0)
                    {
                        result.StatusCode = analysis.FileStatusCode;
                        result.StatusMessage = analysis.FileStatusMessage;
                    }
                    else if (analysis.Validation.ValidRows == 0)
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DPCommonMessages.ImportNothingToSave;
                    }
                    else
                    {
                        var saved = await repository.CommitRowsAsync(analysis.Rows);
                        if (saved.ImportedRows > 0)
                        {
                            result.ResultData = new InstitutionImportCommitResult { ImportedRows = saved.ImportedRows, SkippedRows = analysis.Validation.TotalRows - saved.ImportedRows };
                            result.StatusCode = ErrorCodes.Created;
                            result.StatusMessage = DPCommonMessages.ImportSaved;
                        }
                        else
                        {
                            result.ResultData = analysis.Validation;
                            result.StatusCode = ErrorCodes.UnprocessableEntity;
                            result.StatusMessage = DPCommonMessages.ImportNothingToSave;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.InstitutionImportCommitFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
