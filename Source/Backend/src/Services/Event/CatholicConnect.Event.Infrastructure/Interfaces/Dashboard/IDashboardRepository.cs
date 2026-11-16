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
        /// <returns>The dashboard figures.</returns>
        Task<DashboardResult> GetDashboardAsync();

        #endregion GET Methods
    }
}
