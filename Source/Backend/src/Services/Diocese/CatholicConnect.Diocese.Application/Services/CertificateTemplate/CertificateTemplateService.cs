namespace CatholicConnect.Diocese.Application.Services.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page of the Diocese microservice: the certificate templates of each sacrament (built-in and the diocese's own), the
    /// diocese templates created, edited and deleted there (their layouts are designed and saved through the Report API designer), and the template set for all
    /// the parishes of the diocese.
    /// Service Responsibility:
    /// - Checks the signed-in user, calls ICertificateTemplateRepository, answers every outcome with a catalog StatusCode and StatusMessage and logs failures.
    /// - Keeps the banner images of the diocese templates in DioceseFilePaths.CertificateBannerFolder through IFileHandlerService (the folder the Parish portal
    ///   reads too); two templates never share one file, so a copy gets its own copy of the source's banner.
    /// </summary>
    /// <param name="repository">The certificate template repository.</param>
    /// <param name="fileHandler">The file service of the Diocese file root.</param>
    /// <param name="userContext">The signed-in user.</param>
    /// <param name="logger">The logger.</param>
    public class CertificateTemplateService(ICertificateTemplateRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CertificateTemplateService> logger): ICertificateTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns every active certificate template the diocese sees (the built-in ones and its own) with the ones it set for all parishes marked.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese Report Settings page.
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCertificateTemplatesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the banner image of a diocese template as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The picture of a diocese template's tile on the Report Settings page; the browser never receives a file path.
        /// Request Flow: CertificateTemplateController.GetCertificateTemplateBanner() -> CertificateTemplateService.GetBannerAsync() -> ICertificateTemplateRepository.GetBannerFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked the right on Report Settings.
        /// Business Logic: Only a template of the signed-in user's diocese is read; the file is read under the service file root only. A template without a
        /// banner, one of another diocese or parish, or a missing file answers NotFound (a missing file is logged).
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetBannerFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The diocese template.</param>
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
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.CertificateBannerFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.CertificateBannerFileMissing, id);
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
                            ContentType = string.Equals(Path.GetExtension(fileName), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCertificateBannerFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a diocese template, blank or as an independent copy of a template the diocese sees, with the uploaded banner or a copy of the source's banner.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the Report Settings page; the new template is then designed in the Report API designer.
        /// Request Flow: CertificateTemplateController.CreateCertificateTemplate() -> CertificateTemplateService.CreateTemplateAsync() -> ICertificateTemplateRepository.GetTemplatesAsync(), CreateTemplateAsync() and SetBannerAsync().
        /// Validation Details: CertificateTemplateCreateDTOValidator ran before the action (the banner, when sent, is a PNG or JPEG of at most 1 MB); the request
        /// must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: The template belongs to the signed-in user's diocese. A copy is independent: editing it never changes the source. The name must not be
        /// the name of a built-in template of the sacrament (trimmed, case ignored; checked here from the template list, 409). The procedure refuses a source of
        /// another sacrament, of another diocese or parish, or inactive (422) and a name already used by an active template of the diocese for the sacrament (409).
        /// After the create, an uploaded banner is stored under a server-chosen name; without one, the source's banner file (when it has one) is copied to a new
        /// file, so deleting one banner never removes another's. A source file that is missing is logged and the copy has no banner. The create is all or nothing:
        /// when storing or recording the banner fails, the stored file is removed and the new template is deleted again (DeleteTemplateAsync), so a retry with the
        /// same name is not refused as a duplicate; a removal that fails is logged.
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetTemplatesAsync(), CreateTemplateAsync(), with a banner SetBannerAsync(), and on a banner failure DeleteTemplateAsync().
        /// Response Details: Created "Saved Successfully." with the CertificateTemplateIdentityResult (Id, Code); NotFound "No Record Found."; UnprocessableEntity
        /// DioceseMessages.CertificateTemplateSourceInvalid; Conflict DioceseMessages.CertificateTemplateNameExists (a built-in or a diocese template has the name);
        /// UnAuthorized; InternalServerError (logged, nothing kept).
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description, the template to copy (or none) and the banner (or none).</param>
        /// <returns>The result with the API's message and the new template.</returns>
        public async Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            int? createdId = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if ((await repository.GetTemplatesAsync()).Exists(template => !template.IsCustom && template.SacramentType == input.SacramentType && string.Equals(template.Name.Trim(), input.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DioceseMessages.CertificateTemplateNameExists;
                }
                else
                {
                    var created = await repository.CreateTemplateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)created.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.UnprocessableEntity, DioceseMessages.CertificateTemplateSourceInvalid),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.CertificateTemplateNameExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (result.StatusCode == ErrorCodes.Created && created.Id is int newId)
                    {
                        createdId = newId;
                        if (input.Banner is { Length: > 0 })
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Banner, DioceseFilePaths.CertificateBannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Banner.FileName).ToLowerInvariant()}");
                        }
                        else if (created.SourceBannerFileName is not null)
                        {
                            byte[]? content = await fileHandler.GetFileAsync(DioceseFilePaths.CertificateBannerFolder, created.SourceBannerFileName);
                            if (content is null)
                            {
                                AppLogger.LogWarning(logger, null, DioceseLogMessages.CertificateBannerFileMissing, input.SourceTemplateId);
                            }
                            else
                            {
                                await using var copy = new MemoryStream(content);
                                storedName = Path.GetFileName(await fileHandler.SaveUniqueFileAsync(copy, DioceseFilePaths.CertificateBannerFolder, null, Path.GetExtension(created.SourceBannerFileName).ToLowerInvariant()));
                            }
                        }

                        if (storedName is not null)
                        {
                            var banner = await repository.SetBannerAsync(newId, storedName);
                            staleFile = (CertificateTemplateSaveStatus)banner.Result == CertificateTemplateSaveStatus.Done ? banner.PreviousBannerFileName : storedName;
                        }

                        result.ResultData = new CertificateTemplateIdentityResult { Id = newId, Code = created.Code ?? string.Empty };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.CreateCertificateTemplateFailed, input.SacramentType, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
                staleFile = storedName;
                if (createdId is int orphanId)
                {
                    try
                    {
                        await repository.DeleteTemplateAsync(orphanId);
                    }
                    catch (Exception rollbackEx)
                    {
                        AppLogger.LogWarning(logger, rollbackEx, ReportSettingLogMessages.CertificateTemplateRollbackFailed, orphanId, userContext.DioceseId);
                    }
                }
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.CertificateBannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.CertificateBannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the name and description of a diocese template and replaces or removes its banner.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a diocese template on the Report Settings page (the banner is part of the Edit dialog).
        /// Request Flow: CertificateTemplateController.UpdateCertificateTemplate() -> CertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.GetTemplatesAsync(), UpdateTemplateAsync(), SetBannerAsync() or RemoveBannerAsync().
        /// Validation Details: CertificateTemplateUpdateDTOValidator ran before the action; the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Only an active template of the signed-in user's diocese can be edited (a built-in template or one of another diocese answers NotFound);
        /// the name must not be the name of a built-in template of the template's sacrament (trimmed, case ignored; checked here from the template list, 409) and
        /// must stay unique among the diocese's active templates of the sacrament (the procedure, 409). After the details are saved, a new banner is stored under a
        /// server-chosen name and the replaced file is removed; without a new banner, RemoveBanner clears the banner and removes its file (a template without a
        /// banner is not an error). A stored file that is not recorded is removed again.
        /// Repository Interaction: Calls ICertificateTemplateRepository.GetTemplatesAsync(), UpdateTemplateAsync() and then SetBannerAsync() or RemoveBannerAsync().
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; Conflict DioceseMessages.CertificateTemplateNameExists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The diocese template, its name, description, new banner (or none) and whether the banner is removed.</param>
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
                    var templates = await repository.GetTemplatesAsync();
                    var edited = templates.Find(template => template.IsCustom && template.Id == input.Id);
                    if (edited is not null && templates.Exists(template => !template.IsCustom && template.SacramentType == edited.SacramentType && string.Equals(template.Name.Trim(), input.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DioceseMessages.CertificateTemplateNameExists;
                    }
                    else
                    {
                        var saved = await repository.UpdateTemplateAsync(input);
                        (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)saved.Result switch
                        {
                            CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                            CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            CertificateTemplateSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.CertificateTemplateNameExists),
                            CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                        if (result.StatusCode == ErrorCodes.Success && input.Banner is { Length: > 0 })
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Banner, DioceseFilePaths.CertificateBannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Banner.FileName).ToLowerInvariant()}");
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
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateCertificateTemplateFailed, input.Id, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.CertificateBannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.CertificateBannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Sets a template for all the parishes of the diocese: each of them prints the sacrament's certificate with it until it picks another one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set For All Parishes action of a template on the diocese Report Settings page.
        /// Request Flow: CertificateTemplateController.SetCertificateTemplateForAllParishes() -> CertificateTemplateService.SetForAllParishesAsync() -> ICertificateTemplateRepository.SetForAllParishesAsync().
        /// Validation Details: CertificateTemplateForAllParishesDTOValidator ran before the action; the request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: The template must be a built-in one or one of the diocese's own active templates (422 otherwise). The procedure sets it for the
        /// sacrament and removes every parish's own choice of that sacrament in one transaction; the parishes see it marked "Set By Diocese" and may pick another later.
        /// Repository Interaction: Calls ICertificateTemplateRepository.SetForAllParishesAsync().
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; UnprocessableEntity DioceseMessages.CertificateTemplateInvalid; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The template.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> SetForAllParishesAsync(CertificateTemplateForAllParishesDTO input)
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
                    var saved = await repository.SetForAllParishesAsync(input.TemplateId);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)saved.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.UnprocessableEntity, DioceseMessages.CertificateTemplateInvalid),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SetCertificateTemplateForAllParishesFailed, input.TemplateId, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese template; the parishes that printed with it print their default layout again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of a diocese template on the Report Settings page (after the page asked for confirmation).
        /// Request Flow: CertificateTemplateController.DeleteCertificateTemplate() -> CertificateTemplateService.DeleteTemplateAsync() -> ICertificateTemplateRepository.DeleteTemplateAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: Only an active template of the signed-in user's diocese can be deleted (a built-in template or one of another diocese answers NotFound);
        /// the procedure also removes the setting for all parishes and every parish's choice of it and clears its banner in the same transaction, then the banner
        /// file is removed (a file that cannot be removed is logged and does not fail the delete).
        /// Repository Interaction: Calls ICertificateTemplateRepository.DeleteTemplateAsync().
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The diocese template.</param>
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
                        CertificateTemplateSaveStatus.InvalidTemplate or CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (CertificateTemplateSaveStatus)deleted.Result == CertificateTemplateSaveStatus.Done ? deleted.PreviousBannerFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteCertificateTemplateFailed, id, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.CertificateBannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.CertificateBannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Stops setting a template for all the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stop Setting For All Parishes action of a template on the diocese Report Settings page.
        /// Request Flow: CertificateTemplateController.ClearCertificateTemplateForAllParishes() -> CertificateTemplateService.ClearForAllParishesAsync() -> ICertificateTemplateRepository.ClearForAllParishesAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter checked Read/Write on Report Settings.
        /// Business Logic: The setting is removed only when it names this template (NotFound otherwise); the template itself is kept, so the answer is the update text.
        /// The parishes without a choice of their own print the sacrament's default again.
        /// Repository Interaction: Calls ICertificateTemplateRepository.ClearForAllParishesAsync().
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The template that is set.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> ClearForAllParishesAsync(int id)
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
                    var cleared = await repository.ClearForAllParishesAsync(id);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)cleared.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate or CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ClearCertificateTemplateForAllParishesFailed, id, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
