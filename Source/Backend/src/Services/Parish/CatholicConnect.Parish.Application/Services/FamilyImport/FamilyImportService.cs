namespace CatholicConnect.Parish.Application.Services.FamilyImport
{
    /// <summary>
    /// Business-logic implementation of IFamilyImportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the families and members import page: builds the two-sheet template through ExcelWorkbookHelper (BSoft.XlsxForge), reads
    ///   an upload in memory (never stored), refuses a file that is not the template or holds too many rows, hands the rows to the procedure that checks them (a
    ///   family is imported whole or not at all), turns the error bits into catalog messages, maps the confirm outcomes to explicit status codes and logs
    ///   failures; the parish and the caller are the signed-in user's and a password never appears in any answer.
    /// </summary>
    public class FamilyImportService(IFamilyImportRepository repository, UserContextData userContext, ILogger<FamilyImportService> logger): IFamilyImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the families and members template with the drop-down lists of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: FamilyImportController.GetFamilyTemplate() -> FamilyImportService.GetTemplateAsync() -> IFamilyImportRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A Families sheet and a Members sheet with the headers of FamilyImportTemplate and drop-downs for the lookups and the yes / no columns,
        /// built in memory; no template file is kept on the server.
        /// Repository Interaction: Calls IFamilyImportRepository.GetOptionsAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs carrying the workbook.</returns>
        public async Task<ResultArgs> GetTemplateAsync()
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
                    var options = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult { Content = ExcelWorkbookHelper.BuildTemplate(FamilyImportTemplate.Sheets(options)), ContentType = ExcelWorkbookHelper.ContentType };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ImportTemplateFailed, FamilyImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the pending families and members upload of the parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page; the page shows the upload step when nothing is pending.
        /// Request Flow: FamilyImportController.GetFamilyImport() -> FamilyImportService.GetSummaryAsync() -> IFamilyImportRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One pending upload per parish (the legacy staging tables were shared by every parish).
        /// Repository Interaction: Calls IFamilyImportRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the summary, or null when nothing is pending; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs carrying the summary.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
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
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, FamilyImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pending family rows with the message of each error.
        /// </summary>
        /// <remarks>
        /// Purpose: The Families grids of the import page (server-side paging, search and the filter on errors).
        /// Request Flow: FamilyImportController.GetFamilyImportRows() -> FamilyImportService.GetFamilyRowsAsync() -> IFamilyImportRepository.GetFamilyRowsAsync().
        /// Validation Details: ImportRowQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Turns the ErrorFlags of each row into the catalog messages of ImportErrorMessages.Family.
        /// Repository Interaction: Calls IFamilyImportRepository.GetFamilyRowsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>ResultArgs carrying the page.</returns>
        public async Task<ResultArgs> GetFamilyRowsAsync(ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    var page = await repository.GetFamilyRowsAsync(query);
                    foreach (var row in page.Items)
                    {
                        row.Errors = ImportErrorMessages.Describe(row.ErrorFlags, ImportErrorMessages.Family);
                    }

                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, FamilyImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pending member rows with the message of each error.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members grids of the import page (server-side paging, search and the filter on errors).
        /// Request Flow: FamilyImportController.GetMemberImportRows() -> FamilyImportService.GetMemberRowsAsync() -> IFamilyImportRepository.GetMemberRowsAsync().
        /// Validation Details: ImportRowQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Turns the ErrorFlags of each row into the catalog messages of ImportErrorMessages.Member; the password is never part of a row (the
        /// legacy returned it in plain text).
        /// Repository Interaction: Calls IFamilyImportRepository.GetMemberRowsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>ResultArgs carrying the page.</returns>
        public async Task<ResultArgs> GetMemberRowsAsync(ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    var page = await repository.GetMemberRowsAsync(query);
                    foreach (var row in page.Items)
                    {
                        row.Errors = ImportErrorMessages.Describe(row.ErrorFlags, ImportErrorMessages.Member);
                    }

                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, FamilyImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded families and members file and replaces the pending upload of the parish with its rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the import page.
        /// Request Flow: FamilyImportController.UploadFamilyFile() -> FamilyImportService.UploadAsync() -> ExcelWorkbookHelper.ReadSheets() and IFamilyImportRepository.StageAsync().
        /// Validation Details: ImportFileDTOValidator ran before the action (an .xlsx file of at most 5 MB); the request must carry a user.
        /// Business Logic: Reads both sheets in memory (the file is never stored), refuses a file that is not a workbook, misses a sheet or changed a header, has no
        /// family row or more than ImportLimits.FamilyMaxRows families or ImportLimits.MemberMaxRows members (the legacy staged the families without their members
        /// when the Members headers were wrong and still answered success); the procedure checks every row. A new upload replaces the pending one.
        /// Repository Interaction: Calls IFamilyImportRepository.StageAsync().
        /// Response Details: Success with "Uploaded Successfully." and the summary; UnAuthorized; BadRequest (no file); NotFound (the parish no longer exists);
        /// UnprocessableEntity (not the template, no family, too many rows); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded file.</param>
        /// <returns>ResultArgs carrying the summary.</returns>
        public async Task<ResultArgs> UploadAsync(ImportFileDTO input)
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
                else if (input.File is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.ImportFileRequired;
                }
                else
                {
                    using var content = input.File.OpenReadStream();
                    var read = ExcelWorkbookHelper.ReadSheets(content, FamilyImportTemplate.Sheets());
                    var families = read.Rows(FamilyImportTemplate.FamilySheetName);
                    var members = read.Rows(FamilyImportTemplate.MemberSheetName);
                    if (read.Status != ExcelReadStatus.Read)
                    {
                        (result.StatusCode, result.StatusMessage) = ImportErrorMessages.MapReadFailure(read);
                    }
                    else if (families.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ImportNoRows;
                    }
                    else
                    {
                        var summary = await repository.StageAsync(Path.GetFileName(input.File.FileName), FamilyImportTemplate.ToFamilies(families), FamilyImportTemplate.ToMembers(members));
                        if (summary.BatchId > 0)
                        {
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = ParishMessages.ImportUploaded;
                            result.ResultData = summary;
                        }
                        else
                        {
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = ErrorMessages.NoRecordFound;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadImportFailed, FamilyImportTemplate.LogName, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the families without an error of the pending upload with their members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: FamilyImportController.ConfirmFamilyImport() -> FamilyImportService.ConfirmAsync() -> IFamilyImportRepository.ConfirmAsync().
        /// Validation Details: ImportConfirmDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the upload the user reviewed is saved (a newer upload is refused with Conflict); the codes and e-mails are checked again; every
        /// family without an error is saved with its members, their sign-in rows (Sign-In Access = Yes), their sacrament rows and the head, in one transaction
        /// (the legacy used nested cursors without a transaction and read every parish's staging rows).
        /// Repository Interaction: Calls IFamilyImportRepository.ConfirmAsync().
        /// Response Details: Success with "Imported Successfully." and the counts; UnAuthorized; Conflict (not the pending upload); UnprocessableEntity (every family
        /// has an error); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The pending upload the user reviewed.</param>
        /// <returns>ResultArgs carrying the counts.</returns>
        public async Task<ResultArgs> ConfirmAsync(ImportConfirmDTO input)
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
                    var outcome = await repository.ConfirmAsync(input.BatchId);
                    (result.StatusCode, result.StatusMessage) = ImportErrorMessages.MapCommit((ImportCommitStatus)outcome.Result);
                    result.ResultData = outcome;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ConfirmImportFailed, FamilyImportTemplate.LogName, input.BatchId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending families and members upload of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: FamilyImportController.DiscardFamilyImport() -> FamilyImportService.DiscardAsync() -> IFamilyImportRepository.DiscardAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The staged rows go with the upload; nothing else changes.
        /// Repository Interaction: Calls IFamilyImportRepository.DiscardAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound (nothing pending); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DiscardAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await repository.DiscardAsync() > 0)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DeleteSuccess;
                }
                else
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DiscardImportFailed, FamilyImportTemplate.LogName, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
