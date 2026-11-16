namespace CatholicConnect.Donor.Application.Services.Lookup
{
    /// <summary>
    /// Business-logic implementation of ILookupService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls ILookupRepository and owns every ResultArgs; an empty list is a success.
    /// </summary>
    public class LookupService(ILookupRepository repository, ILogger<LookupService> logger): ILookupService
    {
        #region GET Methods

        /// <summary>
        /// Returns the states.
        /// </summary>
        /// <remarks>
        /// Purpose: The state lists of the donor and organisation forms.
        /// Request Flow: LookupController.GetStates() -> LookupService.GetStatesAsync() -> ILookupRepository.GetStatesAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls ILookupRepository.GetStatesAsync() (Donor.usp_Lookup_Get ActionId 1).
        /// Response Details: Success with "Data Retrieved Successfully." and the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the states.</returns>
        public async Task<ResultArgs> GetStatesAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetStatesAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetLookupFailed, nameof(GetStatesAsync));
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The country lists of the donor and organisation forms.
        /// Request Flow: LookupController.GetCountries() -> LookupService.GetCountriesAsync() -> ILookupRepository.GetCountriesAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls ILookupRepository.GetCountriesAsync() (Donor.usp_Lookup_Get ActionId 2).
        /// Response Details: Success with "Data Retrieved Successfully." and the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the countries.</returns>
        public async Task<ResultArgs> GetCountriesAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetCountriesAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetLookupFailed, nameof(GetCountriesAsync));
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the relation types of family groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The relation list of family group members.
        /// Request Flow: LookupController.GetRelationTypes() -> LookupService.GetRelationTypesAsync() -> ILookupRepository.GetRelationTypesAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls ILookupRepository.GetRelationTypesAsync() (Donor.usp_Lookup_Get ActionId 3).
        /// Response Details: Success with "Data Retrieved Successfully." and the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the relation types.</returns>
        public async Task<ResultArgs> GetRelationTypesAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetRelationTypesAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetLookupFailed, nameof(GetRelationTypesAsync));
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
