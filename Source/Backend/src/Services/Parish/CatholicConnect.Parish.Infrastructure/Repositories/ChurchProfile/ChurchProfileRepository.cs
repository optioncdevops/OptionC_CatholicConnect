namespace CatholicConnect.Parish.Infrastructure.Repositories.ChurchProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IChurchProfileRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ChurchProfile_Get through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ChurchProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IChurchProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the diocese of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese page.
        /// Request Flow: IChurchProfileService.GetDioceseAsync() -> IChurchProfileRepository.GetDioceseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The diocese with its bishop and the parish, mission parish and vicariate counts; null when the parish is gone.
        /// Repository Interaction: Runs StoredProcedure.ChurchProfileGet with ActionId DefaultNumber.One (diocese) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The diocese, or null.
        /// </remarks>
        /// <returns>The diocese or null.</returns>
        public async Task<DioceseProfileResult?> GetDioceseAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var diocese = await dapperHandler.QueryFirstOrDefaultAsync<DioceseProfileResult>(StoredProcedure.ChurchProfileGet, parameters, CommandType.StoredProcedure);
            return diocese;
        }

        /// <summary>
        /// Reads the vicariate of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate page.
        /// Request Flow: IChurchProfileService.GetVicariateAsync() -> IChurchProfileRepository.GetVicariateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The vicariate with its vicar and counts; null when the parish has no vicariate.
        /// Repository Interaction: Runs StoredProcedure.ChurchProfileGet with ActionId DefaultNumber.Two (vicariate) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The vicariate, or null.
        /// </remarks>
        /// <returns>The vicariate or null.</returns>
        public async Task<VicariateProfileResult?> GetVicariateAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var vicariate = await dapperHandler.QueryFirstOrDefaultAsync<VicariateProfileResult>(StoredProcedure.ChurchProfileGet, parameters, CommandType.StoredProcedure);
            return vicariate;
        }

        #endregion GET Methods
    }
}
