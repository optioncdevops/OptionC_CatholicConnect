namespace CatholicConnect.Parish.Application.Contracts.ClusterDashboard
{
    /// <summary>
    /// Business-logic contract of the Cluster Dashboard of the Parish microservice.
    /// </summary>
    public interface IClusterDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Cluster Dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Cluster Dashboard page.
        /// Request Flow: ClusterDashboardController.GetClusterDashboard() -> IClusterDashboardService.GetClusterDashboardAsync() -> IClusterDashboardRepository.GetAsync().
        /// Validation Details: ClusterDashboardQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The parish and the user are the token's; a parish in no live cluster answers NotFound.
        /// Repository Interaction: Calls IClusterDashboardRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a ClusterDashboardResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The parish filter and the period.</param>
        /// <returns>ResultArgs containing the dashboard.</returns>
        Task<ResultArgs> GetClusterDashboardAsync(ClusterDashboardQueryDTO query);

        #endregion GET Methods
    }
}
