namespace CatholicConnect.Donor.Infrastructure.Interfaces.Lookup
{
    /// <summary>
    /// Repository interface of the look-up lists of the Donor app (states, countries, relation types).
    /// Repository Responsibility:
    /// - Declares the calls of Donor.usp_Lookup_Get used by LookupService.
    /// </summary>
    public interface ILookupRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the states.
        /// </summary>
        /// <remarks>
        /// Purpose: The state lists of the donor and organisation forms.
        /// Request Flow: LookupService.GetStatesAsync() -> ILookupRepository.GetStatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Lookup_Get ActionId DefaultNumber.One.
        /// Response Details: The states with IsState = 1, by name.
        /// </remarks>
        /// <returns>The states.</returns>
        Task<List<LookupResult>> GetStatesAsync();

        /// <summary>
        /// Returns the countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The country lists of the donor and organisation forms.
        /// Request Flow: LookupService.GetCountriesAsync() -> ILookupRepository.GetCountriesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Lookup_Get ActionId DefaultNumber.Two.
        /// Response Details: The enabled countries, United States first.
        /// </remarks>
        /// <returns>The countries.</returns>
        Task<List<LookupResult>> GetCountriesAsync();

        /// <summary>
        /// Returns the relation types of family groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The relation list of the family group members.
        /// Request Flow: LookupService.GetRelationTypesAsync() -> ILookupRepository.GetRelationTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Lookup_Get ActionId DefaultNumber.Three.
        /// Response Details: Mother (101) and Father (102).
        /// </remarks>
        /// <returns>The relation types.</returns>
        Task<List<LookupResult>> GetRelationTypesAsync();

        #endregion GET Methods
    }
}
