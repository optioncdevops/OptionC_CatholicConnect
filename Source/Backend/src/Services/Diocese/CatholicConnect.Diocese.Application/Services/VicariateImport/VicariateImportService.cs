namespace CatholicConnect.Diocese.Application.Services.VicariateImport
{
    /// <summary>
    /// Business-logic implementation of IVicariateImportService for the Diocese microservice.
    /// Service Responsibility:
    /// - Builds the template, reads the uploaded workbook in memory, validates every row (shape in code, duplicates and the vicar in the database), saves all rows or none, and
    ///   owns the ResultArgs responses and the logging; the diocese and the user are the signed-in user's.
    /// </summary>
    public class VicariateImportService(IVicariateImportRepository repository, IVicariateRepository vicariateRepository, IExcelWorkbookService excel, UserContextData userContext, ILogger<VicariateImportService> logger): IVicariateImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: VicariateImportController.GetVicariateTemplate() -> VicariateImportService.GetImportTemplateAsync() -> IVicariateRepository.GetVicariateOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Vicariate worksheet with the headings, the Vicar General List worksheet with the active pastors of the diocese as "Id: Name", and the Instructions.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateOptionsAsync() for the vicars.
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the workbook.</returns>
        public async Task<ResultArgs> GetImportTemplateAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var options = await vicariateRepository.GetVicariateOptionsAsync();
                    List<IReadOnlyList<string?>> vicarRows = [[VicariateImportContent.VicarListHeading]];
                    vicarRows.AddRange(options.Vicars.Select(vicar => (IReadOnlyList<string?>)[$"{vicar.Id}: {vicar.Name}"]));
                    byte[] content = excel.CreateWorkbook(
                    [
                        new ExcelSheetData
                        {
                            Name = VicariateImportLimits.VicariateSheetName,
                            Rows = [VicariateImportLimits.Headings],
                            BoldFirstRow = true,
                            DateColumns = [3, 4],
                            DateRows = VicariateImportLimits.MaxDataRows,
                            DateFormat = VicariateImportLimits.DateNumberFormat,
                            ColumnWidths = VicariateImportLimits.ColumnWidths
                        },
                        new ExcelSheetData
                        {
                            Name = VicariateImportLimits.VicarsSheetName,
                            Rows = vicarRows,
                            BoldFirstRow = true,
                            ColumnWidths = [48]
                        },
                        new ExcelSheetData
                        {
                            Name = VicariateImportLimits.InstructionsSheetName,
                            Rows = VicariateImportContent.Instructions,
                            BoldFirstRow = true,
                            ColumnWidths = [120]
                        }
                    ]);
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = VicariateImportLimits.ContentType, FileName = VicariateImportLimits.TemplateFileName };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ImportTemplateFailed, userContext.DioceseId);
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
        /// Purpose: The shared first half of the validation and the commit.
        /// Request Flow: VicariateImportService.ValidateImportAsync() / CommitImportAsync() -> VicariateImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IVicariateImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks every row for required values, lengths, dates, mobile format, e-mail, repeats inside the file, the vicar and, in the database, a name, e-mail or id already used.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; the file is read in memory and never stored.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateOptionsAsync() and IVicariateImportRepository.CheckRowsAsync().
        /// Response Details: A VicariateImportAnalysis: a refusal of the file, or the rows with their validation.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        public async Task<VicariateImportAnalysis> AnalyzeImportAsync(VicariateImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var analysis = new VicariateImportAnalysis();
            if (input.File is null)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileRequired;
                return analysis;
            }

            if (input.File.Length == 0)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileEmpty;
                return analysis;
            }

            if (input.File.Length > VicariateImportLimits.MaxFileBytes)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileTooLarge;
                return analysis;
            }

            if (!input.File.FileName.EndsWith(VicariateImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileType;
                return analysis;
            }

            using var buffer = new MemoryStream();
            await using (var upload = input.File.OpenReadStream())
            {
                await upload.CopyToAsync(buffer);
            }

            byte[] bytes = buffer.ToArray();
            if (bytes is not [VicariateImportLimits.ZipFirstByte, VicariateImportLimits.ZipSecondByte, ..])
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportFileType;
                return analysis;
            }

            buffer.Position = 0;
            var sheet = new ExcelSheetContent();
            try
            {
                sheet = excel.ReadFirstSheet(buffer, VicariateImportLimits.MaxSheetRows, VicariateImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportFileInvalid;
                return analysis;
            }

            for (int column = 0; column < VicariateImportLimits.ColumnCount; column++)
            {
                string heading = sheet.Rows.Count > 0 && sheet.Rows[0].Count > column ? sheet.Rows[0][column]?.Trim() ?? string.Empty : string.Empty;
                if (!string.Equals(heading, VicariateImportLimits.Headings[column], StringComparison.OrdinalIgnoreCase))
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportHeadingWrong, (char)('A' + column), VicariateImportLimits.Headings[column]);
                    return analysis;
                }
            }

            if (sheet.HasMoreRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportTooManyRows;
                return analysis;
            }

            var options = await vicariateRepository.GetVicariateOptionsAsync();
            var vicarIds = options.Vicars.Select(vicar => vicar.Id).ToHashSet();
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours));
            var rows = new List<VicariateImportRowDTO>();
            var errors = new List<VicariateImportErrorResult>();
            var usable = new List<VicariateImportRowDTO>();
            var firstRowOfCode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfEmail = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string[] texts = new string[VicariateImportLimits.ColumnCount];
                for (int column = 0; column < VicariateImportLimits.ColumnCount; column++)
                {
                    texts[column] = column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                if (texts.All(text => text.Length == 0))
                {
                    continue;
                }

                if (rows.Count == VicariateImportLimits.MaxDataRows)
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = DioceseMessages.ImportTooManyRows;
                    return analysis;
                }

                int rowNumber = rowIndex + 1;
                bool rowUsable = true;

                // Vicariate Id: needed only when the diocese types its ids; ignored when it generates them.
                string code = options.IsAutoCode ? string.Empty : texts[0];
                if (!options.IsAutoCode)
                {
                    if (code.Length == 0)
                    {
                        errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.CodeColumnName, Message = DioceseMessages.VicariateCodeRequired });
                        rowUsable = false;
                    }
                    else if (code.Length > VicariateLimits.CodeMaxLength)
                    {
                        errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.CodeColumnName, Message = DioceseMessages.VicariateCodeTooLong });
                        rowUsable = false;
                    }
                    else if (firstRowOfCode.TryGetValue(code, out int firstCodeRow))
                    {
                        errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.CodeColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportCodeRepeated, firstCodeRow) });
                        rowUsable = false;
                    }
                    else
                    {
                        firstRowOfCode[code] = rowNumber;
                    }
                }

                // Vicariate Name.
                if (texts[1].Length == 0)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.NameColumnName, Message = DioceseMessages.VicariateNameRequired });
                    rowUsable = false;
                }
                else if (texts[1].Length > VicariateLimits.NameMaxLength)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.NameColumnName, Message = DioceseMessages.VicariateNameTooLong });
                    rowUsable = false;
                }
                else if (firstRowOfName.TryGetValue(texts[1], out int firstNameRow))
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.NameColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportNameRepeated, firstNameRow) });
                    rowUsable = false;
                }
                else
                {
                    firstRowOfName[texts[1]] = rowNumber;
                }

                // Vicar General: "12: Mary Smith" or "12"; the number must be one of the pastors of the template list.
                int vicarId = texts[2].Length == 0 ? 0 : ConversionHelper.ToInt32(texts[2].Split(':')[0].Trim());
                if (texts[2].Length == 0)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.VicarColumnName, Message = DioceseMessages.VicarRequired });
                    rowUsable = false;
                }
                else if (!vicarIds.Contains(vicarId))
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.VicarColumnName, Message = DioceseMessages.ImportVicarUnknown });
                    rowUsable = false;
                }

                // Establishment Date (required) and Start Date (optional, the establishment date when empty).
                var established = ConversionHelper.ToDateOnlyNull(texts[4], VicariateImportLimits.DateFormat);
                if (texts[4].Length == 0)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EstablishmentDateColumnName, Message = DioceseMessages.EstablishmentDateRequired });
                    rowUsable = false;
                }
                else if (established is null)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EstablishmentDateColumnName, Message = DioceseMessages.ImportDateInvalid });
                    rowUsable = false;
                }
                else if (established.Value > today)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EstablishmentDateColumnName, Message = DioceseMessages.EstablishmentDateInFuture });
                    rowUsable = false;
                }

                var started = texts[3].Length == 0 ? established : ConversionHelper.ToDateOnlyNull(texts[3], VicariateImportLimits.DateFormat);
                if (texts[3].Length > 0 && started is null)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.StartDateColumnName, Message = DioceseMessages.ImportDateInvalid });
                    rowUsable = false;
                }
                else if (texts[3].Length > 0 && started is not null && started.Value > today)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.StartDateColumnName, Message = DioceseMessages.StartDateInFuture });
                    rowUsable = false;
                }
                else if (started is not null && established is not null && established.Value < started.Value)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EstablishmentDateColumnName, Message = DioceseMessages.EstablishmentDateBeforeStart });
                    rowUsable = false;
                }

                // Mobile Number.
                if (texts[5].Length == 0)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.MobileColumnName, Message = DioceseMessages.MobileRequired });
                    rowUsable = false;
                }
                else if (!VicariateImportPatterns.Mobile.IsMatch(texts[5]))
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.MobileColumnName, Message = DioceseMessages.ImportMobileInvalid });
                    rowUsable = false;
                }

                // Email.
                if (texts[6].Length == 0)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EmailColumnName, Message = DioceseMessages.EmailRequired });
                    rowUsable = false;
                }
                else if (texts[6].Length > VicariateLimits.EmailMaxLength)
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EmailColumnName, Message = DioceseMessages.EmailTooLong });
                    rowUsable = false;
                }
                else if (!new EmailAddressAttribute().IsValid(texts[6]))
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EmailColumnName, Message = DioceseMessages.EmailInvalid });
                    rowUsable = false;
                }
                else if (firstRowOfEmail.TryGetValue(texts[6], out int firstEmailRow))
                {
                    errors.Add(new VicariateImportErrorResult { RowNumber = rowNumber, Column = VicariateImportContent.EmailColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportEmailRepeated, firstEmailRow) });
                    rowUsable = false;
                }
                else
                {
                    firstRowOfEmail[texts[6]] = rowNumber;
                }

                var row = new VicariateImportRowDTO
                {
                    RowNumber = rowNumber,
                    Code = code.Length == 0 ? null : code,
                    Name = texts[1],
                    VicarId = vicarId,
                    StartedOn = (started ?? established ?? today).ToDateTime(TimeOnly.MinValue),
                    EstablishedOn = (established ?? today).ToDateTime(TimeOnly.MinValue),
                    Mobile = texts[5],
                    Email = texts[6],
                    Notes = texts[7].Length == 0 ? null : texts[7]
                };
                rows.Add(row);
                if (rowUsable)
                {
                    usable.Add(row);
                }
            }

            if (rows.Count == 0)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportNoRows;
                return analysis;
            }

            if (usable.Count > 0)
            {
                foreach (var taken in await repository.CheckRowsAsync(usable))
                {
                    var (column, message) = (VicariateImportErrorCode)taken.ErrorCode switch
                    {
                        VicariateImportErrorCode.CodeExists => (VicariateImportContent.CodeColumnName, DioceseMessages.VicariateCodeExists),
                        VicariateImportErrorCode.NameExists => (VicariateImportContent.NameColumnName, DioceseMessages.VicariateNameExists),
                        VicariateImportErrorCode.EmailExists => (VicariateImportContent.EmailColumnName, DioceseMessages.VicariateEmailExists),
                        VicariateImportErrorCode.VicarInvalid => (VicariateImportContent.VicarColumnName, DioceseMessages.VicarInvalid),
                        _ => (string.Empty, ErrorMessages.InternalServerError)
                    };
                    errors.Add(new VicariateImportErrorResult { RowNumber = taken.RowNumber, Column = column, Message = message });
                }
            }

            var orderedErrors = errors.OrderBy(error => error.RowNumber).ToList();
            var errorRows = orderedErrors.Select(error => error.RowNumber).ToHashSet();
            if (orderedErrors.Count > VicariateImportLimits.MaxListedErrors)
            {
                orderedErrors = [.. orderedErrors.Take(VicariateImportLimits.MaxListedErrors), new VicariateImportErrorResult { Message = DioceseMessages.ImportErrorsCapped }];
            }

            analysis.Rows = rows;
            analysis.Validation = new VicariateImportValidationResult
            {
                TotalRows = rows.Count,
                ValidRows = rows.Count - errorRows.Count,
                ErrorRows = errorRows.Count,
                Rows = [.. rows.Select(row => new VicariateImportRowResult { RowNumber = row.RowNumber, Code = row.Code, Name = row.Name, IsValid = !errorRows.Contains(row.RowNumber) })],
                Errors = orderedErrors
            };
            return analysis;
        }

        /// <summary>
        /// Validates a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: VicariateImportController.ValidateVicariateImport() -> VicariateImportService.ValidateImportAsync() -> VicariateImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user; the upload validator ran before the action.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a VicariateImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the validation.</returns>
        public async Task<ResultArgs> ValidateImportAsync(VicariateImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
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
                        result.StatusMessage = analysis.Validation.ErrorRows == 0 ? DioceseMessages.ImportValidated : DioceseMessages.ImportValidatedWithErrors;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ImportValidateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Validates a workbook and, when it has no error, saves all its rows as vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: VicariateImportController.CommitVicariateImport() -> VicariateImportService.CommitImportAsync() -> VicariateImportService.AnalyzeImportAsync() and IVicariateImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the validation, repeated on the file that is sent (the client is not trusted to have validated it).
        /// Business Logic: All rows or none, in one transaction; the procedure re-checks the database at the moment of saving.
        /// Repository Interaction: Calls IVicariateImportRepository.CommitRowsAsync().
        /// Response Details: Created with the number of rows and "Imported Successfully."; UnprocessableEntity with the validation when the file has errors; Conflict when another user added data meanwhile; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CommitImportAsync(VicariateImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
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
                    else if (analysis.Validation.ErrorRows > 0)
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DioceseMessages.ImportHasErrors;
                    }
                    else
                    {
                        var saved = await repository.CommitRowsAsync(analysis.Rows);
                        (result.StatusCode, result.StatusMessage) = saved.ImportedRows > 0 && saved.Errors.Count == 0 ? (ErrorCodes.Created, DioceseMessages.ImportSaved) : saved.Errors.Count > 0 ? (ErrorCodes.Conflict, DioceseMessages.ImportConflict) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                        result.ResultData = saved.ImportedRows > 0 && saved.Errors.Count == 0 ? new VicariateImportCommitResult { ImportedRows = saved.ImportedRows } : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ImportCommitFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
