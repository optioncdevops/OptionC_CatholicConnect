namespace CatholicConnect.Event.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Dashboard_Get through IDapperHandler; the parish comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the figures of the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: IDashboardService.GetDashboardAsync() -> DashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the summary row, the revenue rows, the next events, the income rows, the urgent tasks and the event cards (ongoing and upcoming, each with its sponsors and speakers) from the eight result sets of one procedure call; a missing summary row gives an empty result.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet (one action, no ActionId) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DashboardResult.
        /// </remarks>
        /// <param name="query">The optional month filter (year and month together, or neither for every event).</param>
        /// <returns>The dashboard figures.</returns>
        public async Task<DashboardResult> GetDashboardAsync(DashboardQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Dashboard.Year, query.Year, DbType.Int32);
            parameters.Add(Params.Dashboard.Month, query.Month, DbType.Int32);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardGet, parameters, async grid =>
            {
                var summary = await grid.ReadFirstOrDefaultAsync<DashboardResult>() ?? new DashboardResult();
                summary.Revenue = [.. await grid.ReadAsync<DashboardRevenueResult>()];
                summary.NextEvents = [.. await grid.ReadAsync<DashboardEventResult>()];
                summary.Income = [.. await grid.ReadAsync<DashboardIncomeResult>()];
                summary.Tasks = [.. await grid.ReadAsync<DashboardTaskResult>()];
                summary.Cards = [.. await grid.ReadAsync<DashboardCardResult>()];
                var sponsors = (await grid.ReadAsync<DashboardCardSponsorResult>()).ToList();
                var speakers = (await grid.ReadAsync<DashboardCardSpeakerResult>()).ToList();
                foreach (var card in summary.Cards)
                {
                    card.Sponsors = [.. sponsors.Where(sponsor => sponsor.EventId == card.Id)];
                    card.Speakers = [.. speakers.Where(speaker => speaker.EventId == card.Id)];
                }

                return summary;
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        /// <summary>
        /// Reads the events of the signed-in user's parish that overlap a window of dates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Calendar page.
        /// Request Flow: IDashboardService.GetCalendarAsync() -> DashboardRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The parish comes from UserContextData; the window and the optional event type are passed as given.
        /// Repository Interaction: Runs StoredProcedure.CalendarGet (one action, no ActionId) through IDapperHandler.QueryAsync.
        /// Response Details: The events of the window, at most 500, ordered by start.
        /// </remarks>
        /// <param name="query">The window of dates and the optional event type.</param>
        /// <returns>The calendar entries.</returns>
        public async Task<List<CalendarEventResult>> GetCalendarAsync(CalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.StartDate, query.StartDate.Date, DbType.Date);
            parameters.Add(Params.Common.EndDate, query.EndDate.Date, DbType.Date);
            parameters.Add(Params.Common.EventTypeId, query.EventTypeId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<CalendarEventResult>(StoredProcedure.CalendarGet, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods
    }
}
