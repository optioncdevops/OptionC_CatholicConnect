namespace CatholicConnect.Parish.Application.Services.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page of the Parish microservice: the certificate templates of each sacrament (built-in and the parish's own), the one
    /// the parish prints, and the parish templates created, renamed and deleted there (their layouts are designed and saved through the Report API designer).
    /// Service Responsibility:
    /// - Checks the signed-in user, calls ICertificateTemplateRepository, answers every outcome with a catalog StatusCode and StatusMessage and logs failures.
    /// - Keeps the banner images of the parish templates under the service file root (ParishFilePaths.CertificateBannerFolder) through IFileHandlerService.
    /// </summary>
    /// <param name="repository">The certificate template repository.</param>
    /// <param name="fileHandler">The file service of the Parish file root.</param>
    /// <param name="userContext">The signed-in user.</param>
    /// <param name="logger">The logger.</param>
    public class CertificateTemplateService(ICertificateTemplateRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CertificateTemplateService> logger): ICertificateTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns every active certificate template the parish sees (the built-in ones and its own) with the one it prints marked.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Report Settings page.
        /// Request Flow: CertificateTemplateController.GetCertificateTemplates() -> CertificateTemplateService.GetTemplatesAsync() -> ICertificateTemplateRepository.GetTemplatesAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked the right on Report Settings.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetTemplatesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>The result with the templates.</returns>
        public async Task<ResultArgs> GetTemplatesAsync()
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
                    result.ResultData = await repository.GetTemplatesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateTemplatesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the templates a certificate can be printed with and the one the parish prints by default.
        /// </summary>
        /// <remarks>
        /// Purpose: The template choice of the certificate pages (the person's certificate is previewed in the chosen template before it is printed).
        /// Request Flow: CertificateTemplateController.GetCertificateTemplateOptions() -> CertificateTemplateService.GetTemplateOptionsAsync() -> ICertificateTemplateRepository.GetTemplatesAsync().
        /// Validation Details: The request must carry a user (no feature right: the answer holds template names and codes, no personal data).
        /// Business Logic: The same list as Report Settings: the built-in templates and the parish's own, with the parish's choice marked as selected.
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetTemplatesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>The result with the templates.</returns>
        public async Task<ResultArgs> GetTemplateOptionsAsync()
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
                    result.ResultData = await repository.GetTemplatesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateTemplateOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the banner image of a parish template as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The picture of a parish template's tile on the Report Settings page; the browser never receives a file path.
        /// Request Flow: CertificateTemplateController.GetCertificateTemplateBanner() -> CertificateTemplateService.GetBannerAsync() -> ICertificateTemplateRepository.GetBannerFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked the right on Report Settings.
        /// Business Logic: Only a template of the signed-in user's parish is read; the file is read under the service file root only. A template without a
        /// banner, one of another parish or a missing file answers NotFound (a missing file is logged).
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetBannerFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with the file.</returns>
        public async Task<ResultArgs> GetBannerAsync(int id)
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
                    string? fileName = await repository.GetBannerFileNameAsync(id);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.CertificateBannerFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.CertificateBannerFileMissing, id);
                    }

                    if (fileName is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(fileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateBannerFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a parish template, blank or as an independent copy of a template the parish sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the Report Settings page; the new template is then designed in the Report API designer.
        /// Request Flow: CertificateTemplateController.CreateCertificateTemplate() -> CertificateTemplateService.CreateTemplateAsync() -> ICertificateTemplateRepository.CreateTemplateAsync().
        /// Validation Details: CertificateTemplateCreateDTOValidator ran before the action; the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: The template belongs to the signed-in user's parish. A copy is independent: editing it never changes the source. The procedure refuses a
        /// source of another sacrament, of another parish or inactive (422) and a name already used by an active template of the parish for the sacrament (409).
        /// Repository Interaction: Calls ICertificateTemplateRepository.CreateTemplateAsync().
        /// Response Details: Created "Saved Successfully." with the CertificateTemplateCreateResult (Id, Code); NotFound "No Record Found."; UnprocessableEntity
        /// ParishMessages.CertificateTemplateSourceInvalid; Conflict ParishMessages.CertificateTemplateNameExists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The result with the API's message and the new template.</returns>
        public async Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input)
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
                    var created = await repository.CreateTemplateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)created.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateSourceInvalid),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (result.StatusCode == ErrorCodes.Created)
                    {
                        result.ResultData = created;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CreateCertificateTemplateFailed, input.SacramentType, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the banner image of a parish template, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of a parish template on the Report Settings page (the picture its tile shows).
        /// Request Flow: CertificateTemplateController.UploadCertificateTemplateBanner() -> CertificateTemplateService.UploadBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and ICertificateTemplateRepository.SetBannerAsync().
        /// Validation Details: CertificateTemplateBannerDTOValidator ran before the action (a positive template, PNG or JPEG by signature and extension, at most
        /// 1 MB); the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Stores the file under a server-chosen name in the banner folder, records it on the template, then removes the previous file. A template
        /// that is built-in, of another parish or deleted answers NotFound, and the file just stored is removed again (as on any failure).
        /// Repository Interaction: Calls ICertificateTemplateRepository.SetBannerAsync().
        /// Response Details: Success "Updated Successfully."; BadRequest ParishMessages.CertificateBannerRequired; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish template and the image.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> UploadBannerAsync(CertificateTemplateBannerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Banner is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.CertificateBannerRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Banner, ParishFilePaths.CertificateBannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Banner.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetBannerAsync(input.Id, storedName);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)saved.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate or CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (CertificateTemplateSaveStatus)saved.Result == CertificateTemplateSaveStatus.Done ? saved.PreviousBannerFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadCertificateBannerFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.CertificateBannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.CertificateBannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the template the parish prints one sacrament's certificate with.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save action of a sacrament card on the Report Settings page.
        /// Request Flow: CertificateTemplateController.SaveCertificateTemplate() -> CertificateTemplateService.SaveTemplateAsync() -> ICertificateTemplateRepository.SaveTemplateAsync().
        /// Validation Details: CertificateTemplateDTOValidator ran before the action; the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: The procedure refuses a template of another sacrament or an inactive one (422).
        /// Repository Interaction: Calls ICertificateTemplateRepository.SaveTemplateAsync().
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; UnprocessableEntity ParishMessages.CertificateTemplateInvalid; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> SaveTemplateAsync(CertificateTemplateDTO input)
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
                    var saved = await repository.SaveTemplateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)saved.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateInvalid),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCertificateTemplateFailed, input.SacramentType, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Renames a parish template and changes its description.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a parish template on the Report Settings page.
        /// Request Flow: CertificateTemplateController.UpdateCertificateTemplate() -> CertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.UpdateTemplateAsync().
        /// Validation Details: CertificateTemplateUpdateDTOValidator ran before the action; the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Only an active template of the signed-in user's parish can be renamed (a built-in template or one of another parish answers NotFound);
        /// the name must stay unique among the parish's active templates of the sacrament (409).
        /// Repository Interaction: Calls ICertificateTemplateRepository.UpdateTemplateAsync().
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; Conflict ParishMessages.CertificateTemplateNameExists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish template, its name and description.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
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
                    var saved = await repository.UpdateTemplateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)saved.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateCertificateTemplateFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish template; the parish then prints its default layout where it had chosen it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of a parish template on the Report Settings page (after the page asked for confirmation).
        /// Request Flow: CertificateTemplateController.DeleteCertificateTemplate() -> CertificateTemplateService.DeleteTemplateAsync() -> ICertificateTemplateRepository.DeleteTemplateAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Only an active template of the signed-in user's parish can be deleted (a built-in template or one of another parish answers NotFound);
        /// the procedure also removes the parish's choice of it and clears its banner in the same transaction, then the banner file is removed (a file that
        /// cannot be removed is logged and does not fail the delete).
        /// Repository Interaction: Calls ICertificateTemplateRepository.DeleteTemplateAsync().
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> DeleteTemplateAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteTemplateAsync(id);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)deleted.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (CertificateTemplateSaveStatus)deleted.Result == CertificateTemplateSaveStatus.Done ? deleted.PreviousBannerFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteCertificateTemplateFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.CertificateBannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.CertificateBannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the banner image of a parish template and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner action of a parish template on the Report Settings page (after the page asked for confirmation).
        /// Request Flow: CertificateTemplateController.RemoveCertificateTemplateBanner() -> CertificateTemplateService.RemoveBannerAsync() -> ICertificateTemplateRepository.RemoveBannerAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Clears the row first, then the file it named; a template that is built-in, of another parish, deleted or without a banner answers
        /// NotFound; a file that cannot be removed is logged and does not fail the action.
        /// Repository Interaction: Calls ICertificateTemplateRepository.RemoveBannerAsync().
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> RemoveBannerAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var removed = await repository.RemoveBannerAsync(id);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)removed.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate or CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (CertificateTemplateSaveStatus)removed.Result == CertificateTemplateSaveStatus.Done ? removed.PreviousBannerFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.RemoveCertificateBannerFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.CertificateBannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.CertificateBannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
