namespace CatholicConnect.Parish.Infrastructure.Repositories.SacramentalRecord
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISacramentalRecordRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_SacramentalRecord_Manage through IDapperHandler for the parish and the account of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SacramentalRecordRepository(IDapperHandler dapperHandler, UserContextData userContext): ISacramentalRecordRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the members whose records the signed-in member may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Member filter of the Sacramental Records page.
        /// Request Flow: ISacramentalRecordService.GetViewableMembersAsync() -> ISacramentalRecordRepository.GetViewableMembersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId; the procedure answers the member alone, or every live member of the family
        /// when the member is its head (owner decision F4).
        /// Repository Interaction: Runs StoredProcedure.SacramentalRecordManage with ActionId DefaultNumber.One (viewable members) through IDapperHandler.QueryAsync.
        /// Response Details: The viewable members.
        /// </remarks>
        /// <returns>The viewable members.</returns>
        public async Task<List<SacramentalRecordMemberResult>> GetViewableMembersAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var members = await dapperHandler.QueryAsync<SacramentalRecordMemberResult>(StoredProcedure.SacramentalRecordManage, parameters, CommandType.StoredProcedure);
            return [.. members];
        }

        /// <summary>
        /// Reads the register entries of the viewable members, in every parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Sacramental Records page.
        /// Request Flow: ISacramentalRecordService.GetRecordsAsync() -> ISacramentalRecordRepository.GetRecordsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish and the account from UserContextData and the member filter; a member the caller may not see gives no rows, so the
        /// filter cannot reach another family.
        /// Repository Interaction: Runs StoredProcedure.SacramentalRecordManage with ActionId DefaultNumber.Two (records) through IDapperHandler.QueryAsync.
        /// Response Details: The entries, oldest first.
        /// </remarks>
        /// <param name="query">The member filter.</param>
        /// <returns>The entries.</returns>
        public async Task<List<SacramentalRecordResult>> GetRecordsAsync(SacramentalRecordQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, query.MemberId, DbType.Int32);
            var records = await dapperHandler.QueryAsync<SacramentalRecordResult>(StoredProcedure.SacramentalRecordManage, parameters, CommandType.StoredProcedure);
            return [.. records];
        }

        #endregion GET Methods
    }
}
