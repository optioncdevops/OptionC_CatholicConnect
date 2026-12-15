namespace CatholicConnect.Institution.Application.Services.StaffImport
{
    /// <summary>
    /// Business-logic implementation of IStaffImportService for the Institution microservice (Import Staff, Institutions phase IN3 item IN3-5; the pattern of the DPCommon
    /// InstitutionImportService, decision IN28).
    /// Service Responsibility:
    /// - Builds the template, reads the uploaded workbook in memory, checks the shape of every row in code and the rest in the database (Institution.usp_StaffImport_Manage,
    ///   script 829), saves the rows without an error and invites the Can Sign In rows through the shared IInstitutionInvitationService. The institution and the user are the token's.
    /// </summary>
    public class StaffImportService(IStaffImportRepository repository, IJobRoleRepository jobRoleRepository, IInstitutionInvitationService invitationService, IExcelWorkbookService excel, UserContextData userContext, ILogger<StaffImportService> logger): IStaffImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template with the institution's active job roles.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of Import Staff.
        /// Request Flow: StaffImportController.GetStaffTemplate() -> StaffImportService.GetImportTemplateAsync() -> IJobRoleRepository.GetOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Staff worksheet with the headings, the Job Role List and the Instructions.
        /// Repository Interaction: Calls IJobRoleRepository.GetOptionsAsync() (the active roles of the token's institution).
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the workbook.</returns>
        public async Task<ResultArgs> GetImportTemplateAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var roles = await jobRoleRepository.GetOptionsAsync();
                    List<IReadOnlyList<string?>> roleRows = [StaffImportContent.JobRoleListHeadings];
                    roleRows.AddRange(roles.Select(role => (IReadOnlyList<string?>)[role.Name, role.CategoryName]));
                    byte[] content = excel.CreateWorkbook(
                    [
                        new ExcelSheetData
                        {
                            Name = StaffImportLimits.StaffSheetName,
                            Rows = [StaffImportLimits.Headings],
                            BoldFirstRow = true,
                            DateColumns = StaffImportLimits.DateColumns,
                            DateRows = StaffImportLimits.MaxDataRows,
                            DateFormat = StaffImportLimits.DateNumberFormat,
                            ColumnWidths = StaffImportLimits.ColumnWidths
                        },
                        new ExcelSheetData { Name = StaffImportLimits.JobRolesSheetName, Rows = roleRows, BoldFirstRow = true, ColumnWidths = StaffImportLimits.JobRolesColumnWidths },
                        new ExcelSheetData { Name = StaffImportLimits.InstructionsSheetName, Rows = StaffImportContent.Instructions, BoldFirstRow = true, ColumnWidths = StaffImportLimits.InstructionsColumnWidths }
                    ]);
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = StaffImportLimits.ContentType, FileName = StaffImportLimits.TemplateFileName };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.ImportTemplateFailed, userContext.InstitutionId);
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
        /// Request Flow: StaffImportService.ValidateImportAsync() / CommitImportAsync() -> StaffImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IStaffImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, uncompressed size, headings, row count, more than MaxSignInRows rows with Can Sign In); checks the shape of every row (required names, role and date,
        /// lengths, e-mail, Can Sign In Yes / No and its e-mail); the database checks the role by name, duplicates and the Admin rule of Can Sign In.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; only rows without a shape error are sent to the database.
        /// Repository Interaction: Calls IStaffImportRepository.CheckRowsAsync().
        /// Response Details: A StaffImportAnalysis: a refusal of the file, or the rows with their check.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        public async Task<StaffImportAnalysis> AnalyzeImportAsync(StaffImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var analysis = new StaffImportAnalysis();
            if (input.File is null || input.File.Length == 0 || input.File.Length > StaffImportLimits.MaxFileBytes || !input.File.FileName.EndsWith(StaffImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = input.File is null ? DPCommonMessages.ImportFileRequired : input.File.Length == 0 ? DPCommonMessages.ImportFileEmpty : input.File.Length > StaffImportLimits.MaxFileBytes ? DPCommonMessages.ImportFileTooLarge : DPCommonMessages.ImportFileType;
                return analysis;
            }

            using var buffer = new MemoryStream();
            await using (var upload = input.File.OpenReadStream())
            {
                await upload.CopyToAsync(buffer);
            }

            byte[] bytes = buffer.ToArray();
            if (bytes is not [StaffImportLimits.ZipFirstByte, StaffImportLimits.ZipSecondByte, ..])
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileType;
                return analysis;
            }

            buffer.Position = 0;
            var sheet = new ExcelSheetContent();
            try
            {
                sheet = excel.ReadFirstSheet(buffer, StaffImportLimits.MaxSheetRows, StaffImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportFileInvalid;
                return analysis;
            }

            for (int column = 0; column < StaffImportLimits.ColumnCount; column++)
            {
                string heading = sheet.Rows.Count > 0 && sheet.Rows[0].Count > column ? sheet.Rows[0][column]?.Trim() ?? string.Empty : string.Empty;
                if (!string.Equals(heading, StaffImportLimits.Headings[column], StringComparison.OrdinalIgnoreCase))
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = string.Format(CultureInfo.InvariantCulture, DPCommonMessages.ImportHeadingWrong, (char)('A' + column), StaffImportLimits.Headings[column]);
                    return analysis;
                }
            }

            if (sheet.HasMoreRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DPCommonMessages.ImportTooManyRows;
                return analysis;
            }

            string[] columnNames = [.. StaffImportLimits.Headings.Select(heading => heading.TrimEnd(' ', '*'))];
            var allRows = new List<StaffImportRowDTO>();
            var usable = new List<StaffImportRowDTO>();
            var messages = new List<StaffImportMessageResult>();
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string[] texts = new string[StaffImportLimits.ColumnCount];
                for (int column = 0; column < StaffImportLimits.ColumnCount; column++)
                {
                    texts[column] = column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                if (texts.All(text => text.Length == 0))
                {
                    continue;
                }

                if (allRows.Count == StaffImportLimits.MaxDataRows)
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = DPCommonMessages.ImportTooManyRows;
                    return analysis;
                }

                int rowNumber = rowIndex + 1;
                int messagesBefore = messages.Count;

                // First Name, Last Name (required).
                if (texts[StaffImportLimits.FirstNameColumn].Length is 0 or > StaffLimits.NameMaxLength)
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.FirstNameColumn], Message = texts[StaffImportLimits.FirstNameColumn].Length == 0 ? InstitutionMessages.FirstNameRequired : InstitutionMessages.FirstNameTooLong });
                }

                if (texts[StaffImportLimits.LastNameColumn].Length is 0 or > StaffLimits.NameMaxLength)
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.LastNameColumn], Message = texts[StaffImportLimits.LastNameColumn].Length == 0 ? InstitutionMessages.LastNameRequired : InstitutionMessages.LastNameTooLong });
                }

                // Email and Phone: lengths, the e-mail format and the phone rule of Add Staff when given.
                if (texts[StaffImportLimits.EmailColumn].Length > 0 && (texts[StaffImportLimits.EmailColumn].Length > StaffLimits.EmailMaxLength || !new EmailAddressAttribute().IsValid(texts[StaffImportLimits.EmailColumn])))
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.EmailColumn], Message = texts[StaffImportLimits.EmailColumn].Length > StaffLimits.EmailMaxLength ? StaffMessages.EmailTooLong : InstitutionMessages.EmailInvalid });
                }

                if (texts[StaffImportLimits.PhoneColumn].Length > StaffLimits.PhoneMaxLength)
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.PhoneColumn], Message = StaffMessages.PhoneTooLong });
                }
                else if (texts[StaffImportLimits.PhoneColumn].Length > 0 && (!Regex.IsMatch(texts[StaffImportLimits.PhoneColumn], InstitutionProfileLimits.PhonePattern, RegexOptions.None, TimeSpan.FromSeconds(1)) || texts[StaffImportLimits.PhoneColumn].Count(char.IsDigit) < InstitutionProfileLimits.PhoneMinDigits))
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.PhoneColumn], Message = InstitutionProfileMessages.PhoneInvalid });
                }

                // Role (required), Date From (required, yyyy-MM-dd).
                if (texts[StaffImportLimits.RoleColumn].Length == 0)
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.RoleColumn], Message = StaffMessages.ImportRoleRequired });
                }

                var dateFrom = texts[StaffImportLimits.DateFromColumn].Length == 0 ? null : ConversionHelper.ToDateOnlyNull(texts[StaffImportLimits.DateFromColumn], StaffImportLimits.DateFormat);
                if (dateFrom is null)
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.DateFromColumn], Message = texts[StaffImportLimits.DateFromColumn].Length == 0 ? StaffMessages.ImportDateFromRequired : DPCommonMessages.ImportDateInvalid });
                }

                // Can Sign In: Yes / No / empty; Yes needs an e-mail.
                bool canSignIn = string.Equals(texts[StaffImportLimits.CanSignInColumn], StaffImportLimits.Yes, StringComparison.OrdinalIgnoreCase);
                if (texts[StaffImportLimits.CanSignInColumn].Length > 0 && !canSignIn && !string.Equals(texts[StaffImportLimits.CanSignInColumn], StaffImportLimits.No, StringComparison.OrdinalIgnoreCase))
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.CanSignInColumn], Message = StaffMessages.ImportCanSignInInvalid });
                }
                else if (canSignIn && texts[StaffImportLimits.EmailColumn].Length == 0)
                {
                    messages.Add(new StaffImportMessageResult { RowNumber = rowNumber, Column = columnNames[StaffImportLimits.CanSignInColumn], Message = StaffMessages.EmailMissing });
                }

                var row = new StaffImportRowDTO
                {
                    RowNumber = rowNumber,
                    FirstName = texts[StaffImportLimits.FirstNameColumn],
                    LastName = texts[StaffImportLimits.LastNameColumn],
                    Email = texts[StaffImportLimits.EmailColumn].Length == 0 ? null : texts[StaffImportLimits.EmailColumn],
                    Phone = texts[StaffImportLimits.PhoneColumn].Length == 0 ? null : texts[StaffImportLimits.PhoneColumn],
                    RoleName = texts[StaffImportLimits.RoleColumn],
                    DateFrom = dateFrom?.ToString(StaffImportLimits.DateFormat, CultureInfo.InvariantCulture) ?? string.Empty,
                    CanSignIn = canSignIn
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

            if (allRows.Count(row => row.CanSignIn) > StaffImportLimits.MaxSignInRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = StaffMessages.ImportTooManySignIns;
                return analysis;
            }

            if (usable.Count > 0)
            {
                foreach (var finding in await repository.CheckRowsAsync(usable))
                {
                    var (column, message) = (StaffImportCode)finding.ResultCode switch
                    {
                        StaffImportCode.RoleUnknown => (columnNames[StaffImportLimits.RoleColumn], StaffMessages.ImportRoleUnknown),
                        StaffImportCode.Duplicate => (columnNames[StaffImportLimits.RoleColumn], StaffMessages.Duplicate),
                        StaffImportCode.HeadRoleTaken => (columnNames[StaffImportLimits.RoleColumn], StaffMessages.ImportHeadRoleTaken),
                        StaffImportCode.EmailMissing => (columnNames[StaffImportLimits.CanSignInColumn], StaffMessages.EmailMissing),
                        StaffImportCode.AdminOnly => (columnNames[StaffImportLimits.CanSignInColumn], StaffMessages.AdminOnly),
                        _ => (string.Empty, ErrorMessages.InternalServerError)
                    };
                    messages.Add(new StaffImportMessageResult { RowNumber = finding.RowNumber, Column = column, Message = message });
                }
            }

            var errorRows = messages.Select(message => message.RowNumber).ToHashSet();
            var ordered = messages.OrderBy(message => message.RowNumber).ToList();
            if (ordered.Count > StaffImportLimits.MaxListedMessages)
            {
                ordered = [.. ordered.Take(StaffImportLimits.MaxListedMessages), new StaffImportMessageResult { Message = DPCommonMessages.ImportMessagesCapped }];
            }

            analysis.Rows = [.. usable.Where(row => !errorRows.Contains(row.RowNumber))];
            analysis.Validation = new StaffImportValidationResult
            {
                TotalRows = allRows.Count,
                ValidRows = allRows.Count - errorRows.Count,
                ErrorRows = errorRows.Count,
                Rows = [.. allRows.Select(row => new StaffImportRowResult { RowNumber = row.RowNumber, Name = row.LastName + ", " + row.FirstName, RoleName = row.RoleName, CanSignIn = row.CanSignIn, IsValid = !errorRows.Contains(row.RowNumber) })],
                Messages = ordered
            };
            return analysis;
        }

        /// <summary>
        /// Checks a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check step of Import Staff.
        /// Request Flow: StaffImportController.ValidateStaffImport() -> StaffImportService.ValidateImportAsync() -> StaffImportService.AnalyzeImportAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a StaffImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity;
        /// UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the check.</returns>
        public async Task<ResultArgs> ValidateImportAsync(StaffImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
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
                AppLogger.LogError(logger, ex, StaffLogMessages.ImportValidateFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks a workbook again, saves every row without an error in one transaction and invites the Can Sign In rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step of Import Staff.
        /// Request Flow: StaffImportController.CommitStaffImport() -> StaffImportService.CommitImportAsync() -> AnalyzeImportAsync(), IStaffImportRepository.CommitRowsAsync() and IInstitutionInvitationService.InviteStaffAsync().
        /// Validation Details: The same checks as the check step, repeated on the file that is sent (the client is not trusted to have checked it); the procedure re-checks the
        /// database at the moment of saving.
        /// Business Logic: Rows with an error are skipped; the others are saved in one transaction; after the commit each Can Sign In row is invited one by one in this
        /// request (at most StaffImportLimits.MaxSignInRows per file, refused by the check above, so the loop is bounded; each invitation is its own account, token and
        /// mail, 822 action 1, so one batch call would still send the mails one by one). A failed invitation is logged and never undoes the import; Can Sign In can be
        /// switched on again from the list. A unique violation while saving (another session) answers Conflict, nothing saved.
        /// Repository Interaction: Calls IStaffImportRepository.CommitRowsAsync() and IInstitutionInvitationService.InviteStaffAsync() per Can Sign In row.
        /// Response Details: Created with "Imported Successfully." and the imported, skipped and invited counts; UnprocessableEntity with the check when no row can be saved;
        /// Conflict when the staff changed while saving;
        /// BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CommitImportAsync(StaffImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var analysis = await AnalyzeImportAsync(input);
                    var saved = analysis.FileStatusCode == 0 && analysis.Validation.ValidRows > 0 ? await repository.CommitRowsAsync(analysis.Rows) : new StaffImportOutcomeResult();
                    if (analysis.FileStatusCode != 0)
                    {
                        result.StatusCode = analysis.FileStatusCode;
                        result.StatusMessage = analysis.FileStatusMessage;
                    }
                    else if (saved.ImportedRows == StaffImportLimits.CommitConflict)
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = StaffMessages.ImportConflict;
                    }
                    else if (saved.ImportedRows == 0)
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DPCommonMessages.ImportNothingToSave;
                    }
                    else
                    {
                        int invited = 0;
                        foreach (int staffId in saved.SignInStaffIds)
                        {
                            var outcome = await invitationService.InviteStaffAsync(userContext.InstitutionId, staffId);
                            invited += outcome is InstitutionInvitationOutcome.Invited or InstitutionInvitationOutcome.AccessGranted ? 1 : 0;
                        }

                        AppLogger.LogInformation(logger, null, StaffLogMessages.ImportCommitted, userContext.UserId, saved.ImportedRows, userContext.InstitutionId, invited);
                        result.ResultData = new StaffImportCommitResult { ImportedRows = saved.ImportedRows, SkippedRows = analysis.Validation.TotalRows - saved.ImportedRows, InvitedRows = invited };
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = DPCommonMessages.ImportSaved;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.ImportCommitFailed, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
