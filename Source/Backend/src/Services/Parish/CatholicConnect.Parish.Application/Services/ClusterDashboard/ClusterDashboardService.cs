namespace CatholicConnect.Parish.Application.Services.ClusterDashboard
{
    /// <summary>
    /// Business-logic implementation of IClusterDashboardService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the Cluster Dashboard and logs failures; the parish and the user are the token's (the access filter already checked that the
    ///   token's parish is the user's own parish or a parish of its cluster).
    /// </summary>
    public class ClusterDashboardService(IClusterDashboardRepository repository, UserContextData userContext, ILogger<ClusterDashboardService> logger): IClusterDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Cluster Dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Cluster Dashboard page.
        /// Request Flow: ClusterDashboardController.GetClusterDashboard() -> ClusterDashboardService.GetClusterDashboardAsync() -> IClusterDashboardRepository.GetAsync().
        /// Validation Details: ClusterDashboardQueryDTOValidator ran before the action; the request must carry a user (UserContextData.UserId greater than 0).
        /// Business Logic: Reads the dashboard of the token's parish; no cluster (the parish was taken out of its cluster or the cluster deleted) answers NotFound
        /// with "No Record Found."; the figures, totals, events and approvals are the procedure's.
        /// Repository Interaction: Calls IClusterDashboardRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a ClusterDashboardResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The parish filter and the period.</param>
        /// <returns>ResultArgs containing the dashboard.</returns>
        public async Task<ResultArgs> GetClusterDashboardAsync(ClusterDashboardQueryDTO query)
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
                    var dashboard = await repository.GetAsync(query);
                    if (dashboard.Cluster is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = dashboard;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetClusterDashboardFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
