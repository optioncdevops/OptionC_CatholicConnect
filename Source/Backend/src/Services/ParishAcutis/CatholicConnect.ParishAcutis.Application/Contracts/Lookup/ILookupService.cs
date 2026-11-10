namespace CatholicConnect.ParishAcutis.Application.Contracts.Lookup
{
    /// <summary>
    /// Service contract for the country and state lists of the ParishAcutis microservice.
    /// Acts as the business-logic layer between LookupController and ILookupRepository.
    /// Responsibility:
    /// - Declares the methods that return the reference lists of the address forms and wraps every outcome in ResultArgs.
    /// </summary>
    public interface ILookupService
    {
        #region GET Methods

        /// <summary>
        /// Returns the active countries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country select of the address forms.
        /// Request Flow: LookupController.GetCountries() -> ILookupService.GetCountryListAsync() -> ILookupRepository.GetCountryListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded reference list returned whole.
        /// Repository Interaction: Calls ILookupRepository.GetCountryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the countries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the countries.</returns>
        Task<ResultArgs> GetCountryListAsync();

        /// <summary>
        /// Returns the active states of a country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the state select once a country is chosen.
        /// Request Flow: LookupController.GetStates() -> ILookupService.GetStateListAsync() -> ILookupRepository.GetStateListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An empty list is a normal answer (a country without states).
        /// Repository Interaction: Calls ILookupRepository.GetStateListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the states; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="countryId">The country identifier.</param>
        /// <returns>ResultArgs containing the states.</returns>
        Task<ResultArgs> GetStateListAsync(int countryId);

        #endregion GET Methods
    }
}
