namespace CatholicConnect.Donor.Infrastructure.Repositories.Lookup
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILookupRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Lookup_Get through IDapperHandler with the names of Params; only LookupResult rows leave this layer.
    /// </summary>
    public class LookupRepository(IDapperHandler dapperHandler): ILookupRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the states.
        /// </summary>
        /// <remarks>
        /// Purpose: The state lists of the donor and organisation forms.
        /// Request Flow: LookupService.GetStatesAsync() -> LookupRepository.GetStatesAsync() -> Donor.usp_Lookup_Get.
        /// Validation Details: None.
        /// Business Logic: None; a bounded list returned whole.
        /// Repository Interaction: Donor.usp_Lookup_Get ActionId 1 (DefaultNumber.One).
        /// Response Details: Id (dbo.States_Full.ID), Name, Code (the abbreviation), by name.
        /// </remarks>
        /// <returns>The states.</returns>
        public async Task<List<LookupResult>> GetStatesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.LookupGet, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns the countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The country lists of the donor and organisation forms.
        /// Request Flow: LookupService.GetCountriesAsync() -> LookupRepository.GetCountriesAsync() -> Donor.usp_Lookup_Get.
        /// Validation Details: None.
        /// Business Logic: None; a bounded list returned whole.
        /// Repository Interaction: Donor.usp_Lookup_Get ActionId 2 (DefaultNumber.Two).
        /// Response Details: Id (dbo.Countries.ID), Name, Code, United States first.
        /// </remarks>
        /// <returns>The countries.</returns>
        public async Task<List<LookupResult>> GetCountriesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.LookupGet, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns the relation types of family groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The relation list of the family group members.
        /// Request Flow: LookupService.GetRelationTypesAsync() -> LookupRepository.GetRelationTypesAsync() -> Donor.usp_Lookup_Get.
        /// Validation Details: None.
        /// Business Logic: None; a bounded list returned whole.
        /// Repository Interaction: Donor.usp_Lookup_Get ActionId 3 (DefaultNumber.Three).
        /// Response Details: Id (dbo.RelationTypes.RelationId), Name, empty Code.
        /// </remarks>
        /// <returns>The relation types.</returns>
        public async Task<List<LookupResult>> GetRelationTypesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.LookupGet, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods
    }
}
