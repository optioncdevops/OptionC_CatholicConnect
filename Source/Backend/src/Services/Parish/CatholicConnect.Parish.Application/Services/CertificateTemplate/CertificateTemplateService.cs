namespace CatholicConnect.Parish.Application.Services.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page of the Parish microservice: the certificate templates of each sacrament (built-in, of the parish's diocese and
    /// the parish's own), the one the parish prints (its own choice, else the one its diocese set for all parishes), and the parish templates created, edited
    /// with their banner and deleted there (their layouts are designed and saved through the Report API designer).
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
        /// Returns every active certificate template the parish sees (the built-in ones, its diocese's and its own) with the one it prints marked.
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
        /// Returns the banner image of a template of the parish or of its diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The picture of a parish or diocese template's tile on the Report Settings page; the browser never receives a file path.
        /// Request Flow: CertificateTemplateController.GetCertificateTemplateBanner() -> CertificateTemplateService.GetBannerAsync() -> ICertificateTemplateRepository.GetBannerFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked the right on Report Settings.
        /// Business Logic: Only a template of the signed-in user's parish or of its diocese is read (both keep their banners in the same DPCommon folder); the
        /// file is read under the service file root only. A template without a banner, one of another parish or diocese or a missing file answers NotFound (a
        /// missing file is logged).
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetBannerFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The template.</param>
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
        /// Creates a parish template, blank or as an independent copy of a template the parish sees, with its banner.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the Report Settings page; the new template is then designed in the Report API designer.
        /// Request Flow: CertificateTemplateController.CreateCertificateTemplate() -> CertificateTemplateService.CreateTemplateAsync() -> ICertificateTemplateRepository.CreateTemplateAsync(),
        /// IFileHandlerService and ICertificateTemplateRepository.SetBannerAsync().
        /// Validation Details: CertificateTemplateCreateDTOValidator ran before the action (also the banner: PNG or JPEG by signature and extension, at most 1 MB);
        /// the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: The template belongs to the signed-in user's parish. A copy is independent: editing it never changes the source. The source may be a
        /// built-in template, one of the parish's own or one of its diocese. The procedure refuses a source of another sacrament, of another parish or diocese or
        /// inactive (422) and a name already used by an active template of the parish for the sacrament (409). After the create, a new banner is stored under a
        /// server-chosen name; without one, the source's banner file is copied to a new file of the copy (two templates never share one file; a missing source
        /// file is logged and the copy has no banner). A file stored for a banner that could not be recorded is removed again.
        /// Repository Interaction: Calls ICertificateTemplateRepository.CreateTemplateAsync() and, for a banner, ICertificateTemplateRepository.SetBannerAsync().
        /// Response Details: Created "Saved Successfully." with the new template's Result, Id and Code (never a file name); NotFound "No Record Found.";
        /// UnprocessableEntity ParishMessages.CertificateTemplateSourceInvalid; Conflict ParishMessages.CertificateTemplateNameExists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description, the template to copy (or none) and a new banner (or none).</param>
        /// <returns>The result with the API's message and the new template.</returns>
        public async Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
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
                    var created = await repository.CreateTemplateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)created.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateSourceInvalid),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (result.StatusCode == ErrorCodes.Created && created.Id is int newId)
                    {
                        byte[]? sourceBanner = input.Banner is null && created.SourceBannerFileName is not null ? await fileHandler.GetFileAsync(ParishFilePaths.CertificateBannerFolder, created.SourceBannerFileName) : null;
                        if (input.Banner is null && created.SourceBannerFileName is not null && sourceBanner is null)
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.CertificateBannerFileMissing, input.SourceTemplateId);
                        }

                        if (input.Banner is { Length: > 0 })
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Banner, ParishFilePaths.CertificateBannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Banner.FileName).ToLowerInvariant()}");
                        }
                        else if (sourceBanner is not null && created.SourceBannerFileName is not null)
                        {
                            await using var bannerStream = new MemoryStream(sourceBanner, writable: false);
                            storedName = Path.GetFileName(await fileHandler.SaveUniqueFileAsync(bannerStream, ParishFilePaths.CertificateBannerFolder, null, Path.GetExtension(created.SourceBannerFileName).ToLowerInvariant()));
                        }

                        if (storedName is not null)
                        {
                            var banner = await repository.SetBannerAsync(newId, storedName);
                            staleFile = (CertificateTemplateSaveStatus)banner.Result == CertificateTemplateSaveStatus.Done ? banner.PreviousBannerFileName : storedName;
                        }

                        result.ResultData = new CertificateTemplateCreateResult { Result = created.Result, Id = created.Id, Code = created.Code };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CreateCertificateTemplateFailed, input.SacramentType, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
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
        /// Changes the name, the description and the banner (replaced or removed) of a parish template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a parish template on the Report Settings page (the banner is chosen or removed in the same form).
        /// Request Flow: CertificateTemplateController.UpdateCertificateTemplate() -> CertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.UpdateTemplateAsync(),
        /// IFileHandlerService and ICertificateTemplateRepository.SetBannerAsync() or RemoveBannerAsync().
        /// Validation Details: CertificateTemplateUpdateDTOValidator ran before the action (also the banner: PNG or JPEG by signature and extension, at most 1 MB);
        /// the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Only an active template of the signed-in user's parish can be edited (a built-in template, one of the diocese or of another parish
        /// answers NotFound); the name must stay unique among the parish's active templates of the sacrament (409). After the details are saved, a new banner is
        /// stored under a server-chosen name and recorded, then the previous file is removed; without a new banner, RemoveBanner clears the banner and its file
        /// (a template without a banner is not an error). A file stored for a banner that could not be recorded is removed again.
        /// Repository Interaction: Calls ICertificateTemplateRepository.UpdateTemplateAsync(), then SetBannerAsync() or RemoveBannerAsync().
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; Conflict ParishMessages.CertificateTemplateNameExists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish template, its name and description, a new banner (or none) and whether the banner is removed.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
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
                    var saved = await repository.UpdateTemplateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)saved.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (result.StatusCode == ErrorCodes.Success && input.Banner is { Length: > 0 })
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.Banner, ParishFilePaths.CertificateBannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Banner.FileName).ToLowerInvariant()}");
                        var banner = await repository.SetBannerAsync(input.Id, storedName);
                        staleFile = (CertificateTemplateSaveStatus)banner.Result == CertificateTemplateSaveStatus.Done ? banner.PreviousBannerFileName : storedName;
                    }
                    else if (result.StatusCode == ErrorCodes.Success && input.RemoveBanner)
                    {
                        var removed = await repository.RemoveBannerAsync(input.Id);
                        staleFile = (CertificateTemplateSaveStatus)removed.Result == CertificateTemplateSaveStatus.Done ? removed.PreviousBannerFileName : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateCertificateTemplateFailed, input.Id, userContext.ParishId, userContext.UserId);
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

        #endregion DELETE Methods
    }
}
