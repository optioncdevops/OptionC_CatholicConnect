namespace CatholicConnect.Parish.Application.Services.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page of the Parish microservice: the certificate templates of each sacrament and the one the parish prints.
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

        #endregion GET Methods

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
    }
}
