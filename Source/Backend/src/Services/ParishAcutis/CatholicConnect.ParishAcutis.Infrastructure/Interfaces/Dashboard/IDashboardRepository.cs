namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Repository interface for the dashboard of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_Dashboard_Manage call used by DashboardService.
    /// </summary>
    public interface IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard counts of the dioceses and the parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard cards.
        /// Request Flow: IDashboardService.GetDashboardSummaryAsync() -> IDashboardRepository.GetDashboardSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Set-based counts in one round trip; records that are deleted are not counted.
        /// Repository Interaction: Runs StoredProcedure.DashboardManage with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The counts of the dioceses and of the parishes.
        /// </remarks>
        /// <returns>The dashboard counts.</returns>
        Task<DashboardSummaryResult> GetDashboardSummaryAsync();

        #endregion GET Methods
    }
}
