namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReadingPlanRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ReadingPlan_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ReadingPlanRepository(IDapperHandler dapperHandler, UserContextData userContext): IReadingPlanRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every reading plan that runs today with the caller's progress.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading plan card of the Bible readings tab.
        /// Request Flow: IReadingPlanService.GetPlanAsync() -> IReadingPlanRepository.GetPlanAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns every plan that runs today (the parish's plans before a church-wide one, each group oldest first), then the passages of all of them; the passages are grouped by plan and the counts are worked out here.
        /// Repository Interaction: Runs StoredProcedure.ReadingPlanManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A list of ReadingPlanResult (empty when none runs).
        /// </remarks>
        /// <returns>The plans with their passages.</returns>
        public async Task<List<ReadingPlanResult>> GetPlanAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var plans = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReadingPlanManage, parameters, async grid =>
            {
                var headers = (await grid.ReadAsync<ReadingPlanResult>()).ToList();
                var items = (await grid.ReadAsync<ReadingPlanItemResult>()).ToLookup(item => item.PlanId);
                headers.ForEach(header =>
                {
                    header.Items = [.. items[header.Id]];
                    header.TotalCount = header.Items.Count;
                    header.ReadCount = header.Items.Count(item => item.IsRead);
                });
                return headers;
            }, CommandType.StoredProcedure);
            return plans;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Marks a passage read, or takes the mark away again.
        /// </summary>
        /// <remarks>
        /// Purpose: The checkbox of a passage of the reading plan.
        /// Request Flow: IReadingPlanService.CheckItemAsync() -> IReadingPlanRepository.CheckItemAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: A toggle; the procedure refuses a plan that is not available to the parish and a position that is not in the plan.
        /// Repository Interaction: Runs StoredProcedure.ReadingPlanManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result (1 read, 2 unread, 0 not found).
        /// </remarks>
        /// <param name="input">The plan and the position.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ReadingPlanSaveResult> CheckItemAsync(ReadingPlanItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.ReadingPlan.Position, input.Position, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ReadingPlanSaveResult>(StoredProcedure.ReadingPlanManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
