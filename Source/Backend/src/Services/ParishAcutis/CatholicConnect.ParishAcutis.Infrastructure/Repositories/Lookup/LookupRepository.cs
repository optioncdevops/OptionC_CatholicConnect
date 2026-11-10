namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Lookup
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILookupRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_Lookup_Manage through IDapperHandler; only Result DTOs leave this layer.
    /// </summary>
    public class LookupRepository(IDapperHandler dapperHandler): ILookupRepository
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
        public async Task<List<CountryResult>> GetCountryListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            var countries = await dapperHandler.QueryAsync<CountryResult>(StoredProcedure.LookupManage, parameters, CommandType.StoredProcedure);
            return [.. countries];
        }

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
        public async Task<List<StateResult>> GetStateListAsync(int countryId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.CountryId, countryId, DbType.Int32);
            var states = await dapperHandler.QueryAsync<StateResult>(StoredProcedure.LookupManage, parameters, CommandType.StoredProcedure);
            return [.. states];
        }

        #endregion GET Methods
    }
}
