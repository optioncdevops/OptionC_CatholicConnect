namespace CatholicConnect.Event.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Repository interface for the dashboard of the Event microservice.
    /// Repository Responsibility:
    /// - Declares the dashboard read used by DashboardService.
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the figures of the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: IDashboardService -> IDashboardRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The summary, the revenue per currency and the next events are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DashboardResult.
        /// </remarks>
        /// <param name="query">The optional month filter (year and month together, or neither for every event).</param>
        /// <returns>The dashboard figures.</returns>
        Task<DashboardResult> GetDashboardAsync(DashboardQueryDTO query);

        /// <summary>
        /// Reads the events of the signed-in user's parish that overlap a window of dates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Calendar page.
        /// Request Flow: IDashboardService -> IDashboardRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The parish comes from UserContextData; the window and the optional event type are passed as given.
        /// Repository Interaction: Runs StoredProcedure.CalendarGet (one action, no ActionId) through IDapperHandler.QueryAsync.
        /// Response Details: The events of the window, at most 500, ordered by start.
        /// </remarks>
        /// <param name="query">The window of dates and the optional event type.</param>
        /// <returns>The calendar entries.</returns>
        Task<List<CalendarEventResult>> GetCalendarAsync(CalendarQueryDTO query);

        #endregion GET Methods
    }
}
