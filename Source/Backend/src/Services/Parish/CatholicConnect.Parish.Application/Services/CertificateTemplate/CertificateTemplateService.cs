namespace CatholicConnect.Parish.Application.Services.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page of the Parish microservice: the certificate templates of each sacrament (built-in and the parish's own), the one
    /// the parish prints, and the parish templates created, renamed and deleted there (their layouts are designed and saved through the Report API designer).
    /// Service Responsibility:
    /// - Checks the signed-in user, calls ICertificateTemplateRepository, answers every outcome with a catalog StatusCode and StatusMessage and logs failures.
    /// </summary>
    /// <param name="repository">The certificate template repository.</param>
    /// <param name="userContext">The signed-in user.</param>
    /// <param name="logger">The logger.</param>
    public class CertificateTemplateService(ICertificateTemplateRepository repository, UserContextData userContext, ILogger<CertificateTemplateService> logger): ICertificateTemplateService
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
        /// the procedure also removes the parish's choice of it in the same transaction.
        /// Repository Interaction: Calls ICertificateTemplateRepository.DeleteTemplateAsync().
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with the API's message.</returns>
        public async Task<ResultArgs> DeleteTemplateAsync(int id)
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
                    var deleted = await repository.DeleteTemplateAsync(id);
                    (result.StatusCode, result.StatusMessage) = (CertificateTemplateSaveStatus)deleted.Result switch
                    {
                        CertificateTemplateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CertificateTemplateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateTemplateSaveStatus.InvalidTemplate => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        CertificateTemplateSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteCertificateTemplateFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
