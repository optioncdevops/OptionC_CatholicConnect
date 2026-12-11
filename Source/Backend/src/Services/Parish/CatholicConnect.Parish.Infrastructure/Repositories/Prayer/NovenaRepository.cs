namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of INovenaRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Novena_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class NovenaRepository(IDapperHandler dapperHandler, UserContextData userContext): INovenaRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the novenas with the caller's progress and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The Novenas tab of the Prayer page.
        /// Request Flow: INovenaService.GetNovenasAsync() -> INovenaRepository.GetNovenasAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists the novenas of the parish and the templates (in progress first), with the caller's join, reminder, intention and checked days; the checked days come as a second result set and are merged into each novena here.
        /// Repository Interaction: Runs StoredProcedure.NovenaManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of NovenaResult.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<NovenaResult>> GetNovenasAsync(NovenaQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.NovenaManage, parameters, async grid =>
            {
                List<NovenaResult> items = [.. await grid.ReadAsync<NovenaResult>()];
                List<NovenaDayRow> days = [.. await grid.ReadAsync<NovenaDayRow>()];
                foreach (var item in items)
                {
                    item.CheckedDays = [.. days.Where(day => day.NovenaId == item.Id).Select(day => day.DayNo)];
                }

                return new PagedResult<NovenaResult> { Items = items, TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Joins a novena with a reminder time and an intention.
        /// </summary>
        /// <remarks>
        /// Purpose: The Join Novena button.
        /// Request Flow: INovenaService.JoinAsync() -> INovenaRepository.JoinAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a novena that is not shown to the parish or has ended, and a novena the caller already joined.
        /// Repository Interaction: Runs StoredProcedure.NovenaManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result (1 joined, 0 not available, -1 already joined).
        /// </remarks>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<NovenaSaveResult> JoinAsync(NovenaJoinDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Novena.ReminderTime, input.ReminderTime, DbType.String, size: NovenaLimits.ReminderTimeMaxLength);
            parameters.Add(Params.Novena.Intention, input.Intention, DbType.String, size: NovenaLimits.IntentionMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<NovenaSaveResult>(StoredProcedure.NovenaManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Checks a day of a joined novena off, or takes the check away again.
        /// </summary>
        /// <remarks>
        /// Purpose: The numbered day buttons of a novena.
        /// Request Flow: INovenaService.CheckDayAsync() -> INovenaRepository.CheckDayAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: A toggle; the procedure refuses a novena the caller has not joined, a day outside the novena and a day that has not come yet.
        /// Repository Interaction: Runs StoredProcedure.NovenaManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result (1 checked, 2 unchecked, 0 not a day of the novena, -1 not joined, -2 not yet).
        /// </remarks>
        /// <param name="input">The novena and the day.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<NovenaSaveResult> CheckDayAsync(NovenaDayDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Novena.DayNo, input.DayNo, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NovenaSaveResult>(StoredProcedure.NovenaManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reminder time and the intention of a joined novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit button of a joined novena.
        /// Request Flow: INovenaService.UpdateJoinAsync() -> INovenaRepository.UpdateJoinAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: Only the caller's own join of a novena shown to the parish is changed.
        /// Repository Interaction: Runs StoredProcedure.NovenaManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result (1 changed, 0 not joined).
        /// </remarks>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<NovenaSaveResult> UpdateJoinAsync(NovenaJoinDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Novena.ReminderTime, input.ReminderTime, DbType.String, size: NovenaLimits.ReminderTimeMaxLength);
            parameters.Add(Params.Novena.Intention, input.Intention, DbType.String, size: NovenaLimits.IntentionMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<NovenaSaveResult>(StoredProcedure.NovenaManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Leaves a joined novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Leave action of a joined novena.
        /// Request Flow: INovenaService.LeaveAsync() -> INovenaRepository.LeaveAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure removes the caller's join and every day the caller checked off in one transaction.
        /// Repository Interaction: Runs StoredProcedure.NovenaManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result (1 left, 0 not joined).
        /// </remarks>
        /// <param name="id">The novena identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<NovenaSaveResult> LeaveAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NovenaSaveResult>(StoredProcedure.NovenaManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
