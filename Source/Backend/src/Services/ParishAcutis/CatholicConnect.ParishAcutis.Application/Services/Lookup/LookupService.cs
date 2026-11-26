namespace CatholicConnect.ParishAcutis.Application.Services.Lookup
{
    /// <summary>
    /// Business-logic implementation of ILookupService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the country and state lists and logs failures.
    /// </summary>
    public class LookupService(ILookupRepository repository, UserContextData userContext, ILogger<LookupService> logger): ILookupService
    {
        #region GET Methods

        /// <summary>
        /// Returns the active countries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country select of the address forms.
        /// Request Flow: LookupController.GetCountries() -> LookupService.GetCountryListAsync() -> ILookupRepository.GetCountryListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded reference list returned whole.
        /// Repository Interaction: Calls ILookupRepository.GetCountryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the countries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the countries.</returns>
        public async Task<ResultArgs> GetCountryListAsync()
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
                    result.ResultData = await repository.GetCountryListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCountriesFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active states of a country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the state select once a country is chosen.
        /// Request Flow: LookupController.GetStates() -> LookupService.GetStateListAsync() -> ILookupRepository.GetStateListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An empty list is a normal answer (a country without states).
        /// Repository Interaction: Calls ILookupRepository.GetStateListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the states; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="countryId">The country identifier.</param>
        /// <returns>ResultArgs containing the states.</returns>
        public async Task<ResultArgs> GetStateListAsync(int countryId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (countryId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    result.ResultData = await repository.GetStateListAsync(countryId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetStatesFailed, countryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
