namespace CatholicConnect.Parish.Application.Services.StaffImport
{
    /// <summary>
    /// Business-logic implementation of IStaffImportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the staff import page: builds the template through ExcelWorkbookHelper (BSoft.XlsxForge), reads an upload in memory
    ///   (never stored), refuses a file that is not the template or holds too many rows, hands the rows to the procedure that checks them, turns the error bits
    ///   of each row into catalog messages, maps the confirm outcomes to explicit status codes and logs failures; the parish and the caller are the signed-in
    ///   user's and a password never appears in any answer.
    /// </summary>
    public class StaffImportService(IStaffImportRepository repository, UserContextData userContext, ILogger<StaffImportService> logger): IStaffImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the staff template with the drop-down lists of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: StaffImportController.GetStaffTemplate() -> StaffImportService.GetTemplateAsync() -> IStaffImportRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One Staff sheet with the headers of StaffImportTemplate and drop-downs for prefix, gender, blood group, mission parish, state and country
        /// (fed by the hidden Datasource sheet), built in memory; no template file is kept on the server (the legacy read one from the web root with GemBox).
        /// Repository Interaction: Calls IStaffImportRepository.GetOptionsAsync().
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
                    result.ResultData = new FileDownloadResult { Content = ExcelWorkbookHelper.BuildTemplate(StaffImportTemplate.Sheets(options)), ContentType = ExcelWorkbookHelper.ContentType };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ImportTemplateFailed, StaffImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the pending staff upload of the parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page (file, uploader, rows, rows with an error); the page shows the upload step when nothing is pending.
        /// Request Flow: StaffImportController.GetStaffImport() -> StaffImportService.GetSummaryAsync() -> IStaffImportRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One pending upload per parish (the legacy kept one shared staging table and a wizard step for every parish).
        /// Repository Interaction: Calls IStaffImportRepository.GetSummaryAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, StaffImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pending staff rows with the message of each error.
        /// </summary>
        /// <remarks>
        /// Purpose: The grids of the import page (server-side paging, search and the filter on errors).
        /// Request Flow: StaffImportController.GetStaffImportRows() -> StaffImportService.GetRowsAsync() -> IStaffImportRepository.GetRowsAsync().
        /// Validation Details: ImportRowQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Turns the ErrorFlags of each row into the catalog messages of ImportErrorMessages.Staff (the legacy wrote HTML fragments in SQL); the
        /// password is never part of a row (the legacy grid showed it in plain text).
        /// Repository Interaction: Calls IStaffImportRepository.GetRowsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>ResultArgs carrying the page.</returns>
        public async Task<ResultArgs> GetRowsAsync(ImportRowQueryDTO query)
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
                    var page = await repository.GetRowsAsync(query);
                    foreach (var row in page.Items)
                    {
                        row.Errors = ImportErrorMessages.Describe(row.ErrorFlags, ImportErrorMessages.Staff);
                    }

                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, StaffImportTemplate.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded staff file and replaces the pending upload of the parish with its rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the import page.
        /// Request Flow: StaffImportController.UploadStaffFile() -> StaffImportService.UploadAsync() -> ExcelWorkbookHelper.ReadSheets() and IStaffImportRepository.StageAsync().
        /// Validation Details: ImportFileDTOValidator ran before the action (an .xlsx file of at most 5 MB); the request must carry a user.
        /// Business Logic: Reads the Staff sheet in memory (the file is never stored; the legacy kept every upload in the web root), refuses a file that is not a
        /// workbook, misses the sheet or changed a header, has no row or more than ImportLimits.StaffMaxRows rows; the procedure checks every row and keeps the
        /// rows with their error bits. A new upload replaces the pending one.
        /// Repository Interaction: Calls IStaffImportRepository.StageAsync().
        /// Response Details: Success with "Uploaded Successfully." and the summary; UnAuthorized; BadRequest (no file); NotFound (the parish no longer exists);
        /// UnprocessableEntity (not the template, no row, too many rows); InternalServerError (logged).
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
                    var read = ExcelWorkbookHelper.ReadSheets(content, StaffImportTemplate.Sheets());
                    var rows = read.Rows(StaffImportTemplate.SheetName);
                    if (read.Status != ExcelReadStatus.Read)
                    {
                        (result.StatusCode, result.StatusMessage) = ImportErrorMessages.MapReadFailure(read);
                    }
                    else if (rows.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ImportNoRows;
                    }
                    else
                    {
                        var summary = await repository.StageAsync(Path.GetFileName(input.File.FileName), StaffImportTemplate.ToRows(rows));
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
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadImportFailed, StaffImportTemplate.LogName, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the rows without an error of the pending staff upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: StaffImportController.ConfirmStaffImport() -> StaffImportService.ConfirmAsync() -> IStaffImportRepository.ConfirmAsync().
        /// Validation Details: ImportConfirmDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the upload the user reviewed is saved (a newer upload of the parish is refused with Conflict); the codes and sign-in e-mails are
        /// checked again; each saved row becomes a staff member with the Staff role (the legacy wrote no role row and coded one row only), in one transaction.
        /// Repository Interaction: Calls IStaffImportRepository.ConfirmAsync().
        /// Response Details: Success with "Imported Successfully." and the counts; UnAuthorized; Conflict (not the pending upload); UnprocessableEntity (every row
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
                AppLogger.LogError(logger, ex, ParishLogMessages.ConfirmImportFailed, StaffImportTemplate.LogName, input.BatchId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending staff upload of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: StaffImportController.DiscardStaffImport() -> StaffImportService.DiscardAsync() -> IStaffImportRepository.DiscardAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The staged rows go with the upload; nothing else changes.
        /// Repository Interaction: Calls IStaffImportRepository.DiscardAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.DiscardImportFailed, StaffImportTemplate.LogName, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
