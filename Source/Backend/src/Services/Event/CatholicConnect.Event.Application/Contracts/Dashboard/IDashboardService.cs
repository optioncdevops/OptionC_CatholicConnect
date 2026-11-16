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
        /// Validation Details: The request must carry a signed-in user.
        /// Business Logic: Wraps the figures in ResultArgs; a parish without events gives zeros and empty lists, not an error.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the figures, UnAuthorized, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the dashboard figures.</returns>
        Task<ResultArgs> GetDashboardAsync();

        #endregion GET Methods
    }
}
