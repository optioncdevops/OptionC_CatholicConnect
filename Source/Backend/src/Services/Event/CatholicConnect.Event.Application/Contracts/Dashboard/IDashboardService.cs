namespace CatholicConnect.Event.Application.Contracts.Dashboard
{
    /// <summary>
    /// Service contract for the staff dashboard of the Event microservice.
    /// Acts as the business-logic layer between DashboardController and IDashboardRepository.
    /// Responsibility:
    /// - Declares the dashboard read and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the figures of the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: DashboardController -> IDashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The request must carry a signed-in user; the month filter was checked by its validator.
        /// Business Logic: Wraps the figures in ResultArgs; a parish without events gives zeros and empty lists, not an error.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with "Data retrieved successfully." and the figures, UnAuthorized, or InternalServerError.
        /// </remarks>
        /// <param name="query">The optional month filter (year and month together, or neither for every event).</param>
        /// <returns>ResultArgs containing the dashboard figures.</returns>
        Task<ResultArgs> GetDashboardAsync(DashboardQueryDTO query);

        /// <summary>
        /// Returns the events of the signed-in user's parish that overlap a window of dates, for the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: The Calendar page.
        /// Request Flow: DashboardController -> IDashboardService.GetCalendarAsync() -> IDashboardRepository.GetCalendarAsync().
        /// Validation Details: The request must carry a signed-in user; the window was validated before the action.
        /// Business Logic: Wraps the entries in ResultArgs; a window without events gives an empty list, not an error.
        /// Repository Interaction: Calls IDashboardRepository.GetCalendarAsync().
        /// Response Details: Success with "Data retrieved successfully." and the entries, UnAuthorized, or InternalServerError.
        /// </remarks>
        /// <param name="query">The window of dates and the optional event type.</param>
        /// <returns>ResultArgs containing the calendar entries.</returns>
        Task<ResultArgs> GetCalendarAsync(CalendarQueryDTO query);

        #endregion GET Methods
    }
}
