namespace CatholicConnect.Event.Application.Services.OrganizationProfile
{
    /// <summary>
    /// Business-logic implementation of IOrganizationProfileService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Organization Profile page, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish is the signed-in user's, never a value of the request.
    /// </summary>
    public class OrganizationProfileService(IOrganizationProfileRepository repository, UserContextData userContext, ILogger<OrganizationProfileService> logger): IOrganizationProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the organization profile of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Profile form.
        /// Request Flow: OrganizationProfileController.GetOrganizationProfile() -> OrganizationProfileService.GetOrganizationProfileAsync() -> IOrganizationProfileRepository.GetOrganizationProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish without a saved profile gets one pre-filled from the parish record; a parish that is gone answers NotFound.
        /// Repository Interaction: Calls IOrganizationProfileRepository.GetOrganizationProfileAsync().
        /// Response Details: Success with "Data retrieved successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        public async Task<ResultArgs> GetOrganizationProfileAsync()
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
                    var row = await repository.GetOrganizationProfileAsync();
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetOrganizationProfileFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the countries, the states of one country, the industries and the business types.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dependent Country and State selects.
        /// Request Flow: OrganizationProfileController.GetOrganizationProfileOptions() -> OrganizationProfileService.GetOrganizationProfileOptionsAsync() -> IOrganizationProfileRepository.GetOrganizationProfileOptionsAsync().
        /// Validation Details: OrganizationProfileOptionsQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Small global lists returned whole.
        /// Repository Interaction: Calls IOrganizationProfileRepository.GetOrganizationProfileOptionsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The country whose states are listed.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOrganizationProfileOptionsAsync(OrganizationProfileOptionsQueryDTO query)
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
                    result.ResultData = await repository.GetOrganizationProfileOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetOrganizationProfileOptionsFailed, query.CountryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organization profile of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Organization Profile form.
        /// Request Flow: OrganizationProfileController.SaveOrganizationProfile() -> OrganizationProfileService.SaveOrganizationProfileAsync() -> IOrganizationProfileRepository.SaveOrganizationProfileAsync().
        /// Validation Details: OrganizationProfileDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Saved successfully.", UnprocessableEntity when the state does not belong to the country, is required, or the country is invalid.
        /// Repository Interaction: Calls IOrganizationProfileRepository.SaveOrganizationProfileAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveOrganizationProfileAsync(OrganizationProfileDTO input)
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
                    var saved = await repository.SaveOrganizationProfileAsync(input);
                    (result.StatusCode, result.StatusMessage) = (OrganizationProfileSaveStatus)saved.Result switch
                    {
                        OrganizationProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        OrganizationProfileSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, EventMessages.OrganizationStateNotInCountry),
                        OrganizationProfileSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, EventMessages.OrganizationStateRequired),
                        OrganizationProfileSaveStatus.CountryInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.CountryIdInvalid),
                        OrganizationProfileSaveStatus.IndustryInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OrganizationIndustryInvalid),
                        OrganizationProfileSaveStatus.BusinessTypeInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OrganizationBusinessTypeInvalid),
                        OrganizationProfileSaveStatus.ZipInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OrganizationZipInvalid),
                        OrganizationProfileSaveStatus.ZipNotInState => (ErrorCodes.UnprocessableEntity, EventMessages.OrganizationZipNotInState),
                        OrganizationProfileSaveStatus.CurrencyInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.CurrencyInvalid),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveOrganizationProfileFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
