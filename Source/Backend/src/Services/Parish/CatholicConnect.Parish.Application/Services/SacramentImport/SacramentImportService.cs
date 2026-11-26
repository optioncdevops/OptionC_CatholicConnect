namespace CatholicConnect.Parish.Application.Services.SacramentImport
{
    /// <summary>
    /// Business-logic implementation of ISacramentImportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the four register import pages (baptism, holy eucharist, confirmation, matrimony): builds the template of the register
    ///   through ExcelWorkbookHelper, reads an upload in memory (never stored), refuses a file that is not the template or holds too many rows, hands the rows to
    ///   the procedure that checks them, turns the error bits of each row into the register's catalog messages, maps the confirm outcomes to explicit status codes
    ///   and logs failures; the parish and the caller are the signed-in user's.
    /// </summary>
    public class SacramentImportService(ISacramentImportRepository repository, UserContextData userContext, ILogger<SacramentImportService> logger): ISacramentImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the template of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: {Register}ImportController.Get{Register}Template() -> SacramentImportService.GetTemplateAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One sheet with the headers of the register's SacramentImportDefinition (date columns, a gender list for baptism), built in memory; no
        /// template file is kept on the server (the legacy read one from the web root with GemBox).
        /// Repository Interaction: None.
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <returns>ResultArgs carrying the workbook.</returns>
        public Task<ResultArgs> GetTemplateAsync(SacramentImportKind kind)
        {
            var definition = SacramentImportTemplates.For(kind);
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
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult { Content = ExcelWorkbookHelper.BuildTemplate(SacramentImportTemplates.Sheets(definition)), ContentType = ExcelWorkbookHelper.ContentType };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ImportTemplateFailed, definition.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return Task.FromResult(result);
        }

        /// <summary>
        /// Returns the pending upload of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The import page resumes at the review step when an upload is pending.
        /// Request Flow: {Register}ImportController.Get{Register}Import() -> SacramentImportService.GetSummaryAsync() -> ISacramentImportRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None besides the parish scope.
        /// Repository Interaction: Calls ISacramentImportRepository.GetSummaryAsync().
        /// Response Details: Success with the summary or no data; UnAuthorized; Forbidden for a parishioner (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <returns>ResultArgs containing the pending upload, or no data.</returns>
        public async Task<ResultArgs> GetSummaryAsync(SacramentImportKind kind)
        {
            var definition = SacramentImportTemplates.For(kind);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    // The pending upload holds the register's personal data (names, dates, parents): a staff screen, never for a parishioner of role 10.
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetSummaryAsync(kind);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, definition.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the rows of the pending upload with their error messages.
        /// </summary>
        /// <remarks>
        /// Purpose: The review grid of the import page.
        /// Request Flow: {Register}ImportController.Get{Register}ImportRows() -> SacramentImportService.GetRowsAsync() -> ISacramentImportRepository.GetRowsAsync().
        /// Validation Details: ImportRowQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Each row's ErrorFlags become the register's messages (SacramentImportDefinition.Errors).
        /// Repository Interaction: Calls ISacramentImportRepository.GetRowsAsync().
        /// Response Details: Success with the page; UnAuthorized; Forbidden for a parishioner (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="query">The paging, the error filter and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRowsAsync(SacramentImportKind kind, ImportRowQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var definition = SacramentImportTemplates.For(kind);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    // The rows hold the register's personal data: a staff screen, never for a parishioner of role 10.
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var page = await repository.GetRowsAsync(kind, query);
                    foreach (var row in page.Items)
                    {
                        row.Errors = ImportErrorMessages.Describe(row.ErrorFlags, definition.Errors);
                    }

                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetImportFailed, definition.LogName, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded workbook, checks its rows and keeps them as the pending upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload step of the import page.
        /// Request Flow: {Register}ImportController.Upload{Register}File() -> SacramentImportService.UploadAsync() -> ISacramentImportRepository.StageAsync().
        /// Validation Details: ImportFileDTOValidator ran before the action (size, extension, signature); the request must carry a user.
        /// Business Logic: Reads the register's sheet in memory; a file that is not a workbook or not the template, or with more than 2,000 rows, is refused
        /// (UnprocessableEntity with its message); an empty sheet is refused; the rows replace the pending upload of the register and the procedure checks them.
        /// Repository Interaction: Calls ISacramentImportRepository.StageAsync().
        /// Response Details: Success with "Uploaded Successfully." and the summary; UnAuthorized; BadRequest; UnprocessableEntity; NotFound when the parish is gone;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="input">The upload.</param>
        /// <returns>ResultArgs containing the summary of the upload.</returns>
        public async Task<ResultArgs> UploadAsync(SacramentImportKind kind, ImportFileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var definition = SacramentImportTemplates.For(kind);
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
                    var read = ExcelWorkbookHelper.ReadSheets(content, SacramentImportTemplates.Sheets(definition));
                    var rows = read.Rows(definition.SheetName);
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
                        var summary = await repository.StageAsync(kind, Path.GetFileName(input.File.FileName), SacramentImportTemplates.ToRows(definition, rows));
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
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadImportFailed, definition.LogName, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the rows without an error of the pending upload as register entries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step of the import page.
        /// Request Flow: {Register}ImportController.Confirm{Register}Import() -> SacramentImportService.ConfirmAsync() -> ISacramentImportRepository.ConfirmAsync().
        /// Validation Details: ImportConfirmDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the conflicts again (codes, members, baptisms) and saves in one transaction; the outcome maps to Success "Imported
        /// Successfully.", Conflict (the upload was replaced or removed) or UnprocessableEntity (every row has an error).
        /// Repository Interaction: Calls ISacramentImportRepository.ConfirmAsync().
        /// Response Details: The mapped status with the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="input">The pending upload.</param>
        /// <returns>ResultArgs with the outcome and the counts.</returns>
        public async Task<ResultArgs> ConfirmAsync(SacramentImportKind kind, ImportConfirmDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var definition = SacramentImportTemplates.For(kind);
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
                    var outcome = await repository.ConfirmAsync(kind, input.BatchId);
                    (result.StatusCode, result.StatusMessage) = ImportErrorMessages.MapCommit((ImportCommitStatus)outcome.Result);
                    result.ResultData = outcome;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ConfirmImportFailed, definition.LogName, input.BatchId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes the pending upload of the register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: {Register}ImportController.Discard{Register}Import() -> SacramentImportService.DiscardAsync() -> ISacramentImportRepository.DiscardAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The rows go with the upload.
        /// Repository Interaction: Calls ISacramentImportRepository.DiscardAsync().
        /// Response Details: Success with "Deleted Successfully."; NotFound when nothing is pending; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DiscardAsync(SacramentImportKind kind)
        {
            var definition = SacramentImportTemplates.For(kind);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await repository.DiscardAsync(kind) > 0)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.DiscardImportFailed, definition.LogName, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
