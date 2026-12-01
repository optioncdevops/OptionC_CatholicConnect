namespace CatholicConnect.ParishAcutis.Application.Contracts.Dashboard
{
    /// <summary>
    /// Service contract for the dashboard of the ParishAcutis microservice.
    /// Acts as the business-logic layer between DashboardController and IDashboardRepository.
    /// Responsibility:
    /// - Declares the method that returns the dashboard counts and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts of the dioceses and the parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard cards.
        /// Request Flow: DashboardController.GetDashboardSummary() -> IDashboardService.GetDashboardSummaryAsync() -> IDashboardRepository.GetDashboardSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Counts only; no record, name or contact is returned.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the dashboard counts.</returns>
        Task<ResultArgs> GetDashboardSummaryAsync();

        #endregion GET Methods
    }
}
