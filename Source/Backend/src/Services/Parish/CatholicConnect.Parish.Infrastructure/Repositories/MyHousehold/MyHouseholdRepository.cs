namespace CatholicConnect.Parish.Infrastructure.Repositories.MyHousehold
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMyHouseholdRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MyHousehold_Manage through IDapperHandler for the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class MyHouseholdRepository(IDapperHandler dapperHandler, UserContextData userContext): IMyHouseholdRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the household of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Household card of the Family Profile in the Member Portal.
        /// Request Flow: IMyHouseholdService.GetMyHouseholdAsync() -> IMyHouseholdRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure finds the member of UserContextData.UserId in UserContextData.ParishId, its family and the live household holding it.
        /// Repository Interaction: Runs StoredProcedure.MyHouseholdManage with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A MyHouseholdResult, or null when the family is in no household (or the account has no member).
        /// </remarks>
        /// <returns>The household, or null.</returns>
        public async Task<MyHouseholdResult?> GetSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<MyHouseholdResult>(StoredProcedure.MyHouseholdManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads whether the signed-in member is the Head of Household and, for the head, the families of the household and their members.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Household page of the Member Portal.
        /// Request Flow: IMyHouseholdService.GetMyHouseholdFamiliesAsync() -> IMyHouseholdRepository.GetFamiliesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure answers the families and members only when the caller's member is Parish.Household.HeadMemberId of the household of its
        /// family; otherwise IsHead is false and both lists are empty.
        /// Repository Interaction: Runs StoredProcedure.MyHouseholdManage with ActionId DefaultNumber.Two (families) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A MyHouseholdFamiliesResult.
        /// </remarks>
        /// <returns>The flag, the families and the members.</returns>
        public async Task<MyHouseholdFamiliesResult> GetFamiliesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var families = await dapperHandler.QueryMultipleAsync(StoredProcedure.MyHouseholdManage, parameters, async grid => new MyHouseholdFamiliesResult
            {
                IsHead = await grid.ReadSingleAsync<bool>(),
                Families = [.. await grid.ReadAsync<MyHouseholdFamilyResult>()],
                Members = [.. await grid.ReadAsync<MyHouseholdMemberResult>()]
            }, CommandType.StoredProcedure);
            return families;
        }

        #endregion GET Methods
    }
}
