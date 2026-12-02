namespace CatholicConnect.Parish.Application.Services.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page of the Parish microservice: the certificate templates of each sacrament and the one the parish prints.
    /// Service Responsibility:
    /// - Checks the signed-in user, calls ICertificateTemplateRepository, stores and removes the preview images of custom templates under the service
    ///   file root, answers every outcome with a catalog StatusCode and StatusMessage and logs failures.
    /// </summary>
    /// <param name="repository">The certificate template repository.</param>
    /// <param name="fileHandler">The file handler of the service file root.</param>
    /// <param name="userContext">The signed-in user.</param>
    /// <param name="logger">The logger.</param>
    public class CertificateTemplateService(ICertificateTemplateRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CertificateTemplateService> logger): ICertificateTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns every active certificate template with the one the parish prints marked.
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
        /// Returns the template code the parish prints each sacrament's certificate with.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the certificate pages which layout to ask the Report API for.
        /// Request Flow: CertificateTemplateController.GetSelectedCertificateTemplates() -> CertificateTemplateService.GetSelectedTemplatesAsync() -> ICertificateTemplateRepository.GetSelectedTemplatesAsync().
        /// Validation Details: The request must carry a user (no feature right: the answer holds the template codes and no personal data).
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetSelectedTemplatesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the codes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>The result with the selected codes.</returns>
        public async Task<ResultArgs> GetSelectedTemplatesAsync()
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
                    result.ResultData = await repository.GetSelectedTemplatesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSelectedCertificateTemplatesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the preview image of a template the parish may use, as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the image on a template tile of the Report Settings page; the browser never receives a path.
        /// Request Flow: CertificateTemplateController.GetCertificateTemplateImage() -> CertificateTemplateService.GetTemplateImageAsync() -> ICertificateTemplateRepository.GetTemplateFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked the right on Report Settings.
        /// Business Logic: Reads the file under the service file root only; a template without an image, one of another parish, or a missing file answers NotFound.
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetTemplateFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The result with the file.</returns>
        public async Task<ResultArgs> GetTemplateImageAsync(int templateId)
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
                    var file = await repository.GetTemplateFileAsync(templateId);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.CertificateTemplateFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.CertificateTemplateImageMissing, templateId, userContext.ParishId);
                    }

                    if (file is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(file.StoredFileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateTemplateImageFailed, templateId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the preview image and adds a custom template of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save action of the Add Template page of Report Settings.
        /// Request Flow: CertificateTemplateController.SaveCustomCertificateTemplate() -> CertificateTemplateService.AddCustomTemplateAsync() -> IFileHandlerService.SaveFileAsAsync() and ICertificateTemplateRepository.AddCustomTemplateAsync().
        /// Validation Details: CustomCertificateTemplateDTOValidator ran before the action (name, description, PNG or JPEG image of at most 2 MB); the request must carry a user.
        /// Business Logic: Stores the image under a server-chosen name in the certificate template folder, then records the template; the image of a refused or failed insert is removed.
        /// Repository Interaction: Calls ICertificateTemplateRepository.AddCustomTemplateAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; BadRequest without an image; UnAuthorized; NotFound; Conflict ParishMessages.CertificateTemplateNameExists; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sacrament, name, description and image.</param>
        /// <returns>The result with the outcome.</returns>
        public async Task<ResultArgs> AddCustomTemplateAsync(CustomCertificateTemplateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Image is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.CertificateTemplateImageRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, ParishFilePaths.CertificateTemplateFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.AddCustomTemplateAsync(input, Path.GetFileName(input.Image.FileName), storedName);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (CertificateTemplateSaveStatus)saved.Result switch
                    {
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.DuplicateName => (ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    staleFile = saved.Result > 0 ? null : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCustomCertificateTemplateFailed, input.SacramentType, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.CertificateTemplateFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.CertificateTemplateImageCleanupFailed, staleFile);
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
                        CertificateTemplateSaveStatus.DuplicateName => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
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

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom template of the parish and its preview image.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a custom template tile on the Report Settings page.
        /// Request Flow: CertificateTemplateController.DeleteCustomCertificateTemplate() -> CertificateTemplateService.DeleteCustomTemplateAsync() -> ICertificateTemplateRepository.DeleteCustomTemplateAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Deletes the row first (a catalog layout or a template of another parish is NotFound; a parish that printed with it falls back to the
        /// default), then the image it named; an image that cannot be removed is logged and does not fail the delete.
        /// Repository Interaction: Calls ICertificateTemplateRepository.DeleteCustomTemplateAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The result with the outcome.</returns>
        public async Task<ResultArgs> DeleteCustomTemplateAsync(int templateId)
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
                    var deleted = await repository.DeleteCustomTemplateAsync(templateId);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)deleted.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        CertificateTemplateSaveStatus.DuplicateName => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (CertificateTemplateSaveStatus)deleted.Result == CertificateTemplateSaveStatus.Done ? deleted.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteCustomCertificateTemplateFailed, templateId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.CertificateTemplateFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.CertificateTemplateImageCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
