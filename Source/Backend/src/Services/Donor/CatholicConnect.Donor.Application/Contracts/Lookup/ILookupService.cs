namespace CatholicConnect.Donor.Application.Contracts.Lookup
{
    /// <summary>
    /// Service contract of the look-up lists of the Donor app (states, countries, relation types).
    /// Acts as the business-logic layer between LookupController and ILookupRepository.
    /// </summary>
    public interface ILookupService
    {
        #region GET Methods

        /// <summary>
        /// Returns the states.
        /// </summary>
        /// <remarks>
        /// Purpose: The state lists of the donor and organisation forms.
        /// Request Flow: LookupController.GetStates() -> ILookupService.GetStatesAsync() -> ILookupRepository.GetStatesAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls ILookupRepository.GetStatesAsync().
        /// Response Details: ResultArgs with the list, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the states.</returns>
        Task<ResultArgs> GetStatesAsync();

        /// <summary>
        /// Returns the countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The country lists of the donor and organisation forms.
        /// Request Flow: LookupController.GetCountries() -> ILookupService.GetCountriesAsync() -> ILookupRepository.GetCountriesAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls ILookupRepository.GetCountriesAsync().
        /// Response Details: ResultArgs with the list, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the countries.</returns>
        Task<ResultArgs> GetCountriesAsync();

        /// <summary>
        /// Returns the relation types of family groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The relation list of family group members.
        /// Request Flow: LookupController.GetRelationTypes() -> ILookupService.GetRelationTypesAsync() -> ILookupRepository.GetRelationTypesAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls ILookupRepository.GetRelationTypesAsync().
        /// Response Details: ResultArgs with the list, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the relation types.</returns>
        Task<ResultArgs> GetRelationTypesAsync();

        #endregion GET Methods
    }
}
