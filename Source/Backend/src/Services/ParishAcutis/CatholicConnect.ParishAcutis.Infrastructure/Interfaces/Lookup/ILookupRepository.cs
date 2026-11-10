namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Lookup
{
    /// <summary>
    /// Repository interface for the country and state lists of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_Lookup_Manage calls used by LookupService.
    /// </summary>
    public interface ILookupRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the active countries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country select of the address forms.
        /// Request Flow: ILookupService.GetCountryListAsync() -> ILookupRepository.GetCountryListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A bounded reference list returned whole, ordered by name, with the flag that says whether the country has states.
        /// Repository Interaction: Runs StoredProcedure.LookupManage with ActionId DefaultNumber.One (countries) through IDapperHandler.QueryAsync.
        /// Response Details: The countries.
        /// </remarks>
        /// <returns>The countries.</returns>
        Task<List<CountryResult>> GetCountryListAsync();

        /// <summary>
        /// Reads the active states of a country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the state select once a country is chosen.
        /// Request Flow: ILookupService.GetStateListAsync() -> ILookupRepository.GetStateListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A bounded reference list returned whole, ordered by name; empty for a country without states or an unknown country.
        /// Repository Interaction: Runs StoredProcedure.LookupManage with ActionId DefaultNumber.Two (states of a country) through IDapperHandler.QueryAsync.
        /// Response Details: The states.
        /// </remarks>
        /// <param name="countryId">The country identifier.</param>
        /// <returns>The states of the country.</returns>
        Task<List<StateResult>> GetStateListAsync(int countryId);

        #endregion GET Methods
    }
}
