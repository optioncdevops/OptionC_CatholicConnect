namespace CatholicConnect.Parish.Infrastructure.Interfaces.ClusterDashboard
{
    /// <summary>
    /// Data-access contract of the Cluster Dashboard of the Parish microservice.
    /// </summary>
    public interface IClusterDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Cluster Dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Cluster Dashboard page.
        /// Request Flow: IClusterDashboardService.GetClusterDashboardAsync() -> IClusterDashboardRepository.GetAsync() -> SQL Server.
        /// Validation Details: ClusterDashboardQueryDTOValidator ran before the action.
        /// Business Logic: The parish and the user are the token's; the procedure finds the cluster of the parish and narrows the figures to the filter.
        /// Repository Interaction: Runs StoredProcedure.ClusterDashboardGet (six result sets).
        /// Response Details: The dashboard; Cluster is null when the parish is in no live cluster.
        /// </remarks>
        /// <param name="query">The parish filter and the period.</param>
        /// <returns>The dashboard.</returns>
        Task<ClusterDashboardResult> GetAsync(ClusterDashboardQueryDTO query);

        #endregion GET Methods
    }
}
