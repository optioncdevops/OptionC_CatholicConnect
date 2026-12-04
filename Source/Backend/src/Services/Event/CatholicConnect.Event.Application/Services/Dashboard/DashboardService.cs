namespace CatholicConnect.Event.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the Dashboard page; the parish is the signed-in user's (UserContextData), never a value of the request.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, IAuthenticationRepository authenticationRepository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the figures of the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: DashboardController.GetDashboard() -> DashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The request must carry a user; the month filter was checked by its validator.
        /// Business Logic: A parish without events gives zeros and empty lists with the success message; the month filter is passed on as it arrives. Every part of the figures is kept only when the role has a Read right on a page that owns it (DashboardAccessFilter: events, orders, attendees, finance, tasks, speakers, sponsors); the other parts are zeros and empty lists and Access tells the page which parts to hide (D58).
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync() and IAuthenticationRepository.GetAccessRightAsync() for the pages behind each part.
        /// Response Details: Success with "Data retrieved successfully." and the figures; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The optional month filter (year and month together, or neither for every event).</param>
        /// <returns>ResultArgs containing the dashboard figures.</returns>
        public async Task<ResultArgs> GetDashboardAsync(DashboardQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var data = await repository.GetDashboardAsync(query);
                    DashboardAccessFilter.Apply(data, await DashboardAccessFilter.GetAccessAsync(authenticationRepository));
                    result.ResultData = data;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetDashboardFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the events of the signed-in user's parish that overlap a window of dates, for the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: The Calendar page.
        /// Request Flow: DashboardController.GetCalendar() -> DashboardService.GetCalendarAsync() -> IDashboardRepository.GetCalendarAsync().
        /// Validation Details: The request must carry a user; the window was validated before the action.
        /// Business Logic: A window without events gives an empty list with the success message.
        /// Repository Interaction: Calls IDashboardRepository.GetCalendarAsync().
        /// Response Details: Success with "Data retrieved successfully." and the entries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The window of dates and the optional event type.</param>
        /// <returns>ResultArgs containing the calendar entries.</returns>
        public async Task<ResultArgs> GetCalendarAsync(CalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetCalendarAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetCalendarFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
