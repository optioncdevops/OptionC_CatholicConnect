namespace CatholicConnect.JobPortal.Application.Services.Dashboard
{
    /// <summary>
    /// The dashboards of the Job Portal roles (phase JP9, PHASE.md B1, B2, D9-1 to D9-8).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the poster and the seeker dashboard and maps every DashboardStatus code of usp_Dashboard_Manage to a catalog message. The
    ///   procedure re-reads the role and the unit from the token's account (fn_PosterUnit, fn_SeekerAccount).
    /// - Works out the seeker's completeness with ProfileCompletenessCalculator, as My Profile does. The logs carry ids only.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the poster dashboard of the signed-in account's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing page of a Poster (B1).
        /// Request Flow: DashboardController.GetPosterDashboard() -> DashboardService.GetPosterDashboardAsync() -> IDashboardRepository.GetPosterDashboardAsync().
        /// Business Logic: The unit's jobs by shown state (Closed only for the last 30 days), the applicants of the Open and Scheduled jobs by status, closing
        /// soon, the interviews of the next 7 days (the minor rule live), the invitations Pending and Applied in the last 30 days; every Poster of the unit sees
        /// the same figures.
        /// Response Details: Success with "Data retrieved successfully."; Forbidden with "Only a job poster of a diocese, parish or organization can do this.";
        /// InternalServerError (logged with the account id only).
        /// </remarks>
        /// <returns>ResultArgs with a PosterDashboardResult, or Forbidden.</returns>
        public async Task<ResultArgs> GetPosterDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetPosterDashboardAsync();
                (result.StatusCode, result.StatusMessage) = (DashboardStatus)read.Result switch
                {
                    DashboardStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    DashboardStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    DashboardStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.DashboardFailed, (int)DefaultNumber.One, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the seeker dashboard of the signed-in account with the profile completeness.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing page of a Job Seeker (B2). Jobs for You is read by the page through JobSearch/GetJobsForYou (D9-6), not here.
        /// Request Flow: DashboardController.GetSeekerDashboard() -> DashboardService.GetSeekerDashboardAsync() -> IDashboardRepository.GetSeekerDashboardAsync().
        /// Business Logic: The seeker's own figures only; the completeness is the share of the eight items done, rounded down, and the missing codes in order
        /// (ProfileCompletenessCalculator, the same answer as GetMyProfile).
        /// Response Details: Success with "Data retrieved successfully."; Forbidden with "This page is for job seekers."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with a SeekerDashboardResult, or Forbidden.</returns>
        public async Task<ResultArgs> GetSeekerDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetSeekerDashboardAsync();
                (result.StatusCode, result.StatusMessage) = (DashboardStatus)read.Result switch
                {
                    DashboardStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    DashboardStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    DashboardStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                if (result.StatusCode == ErrorCodes.Success && read.Data is not null)
                {
                    read.Data.Completeness = ProfileCompletenessCalculator.From(read.Data.CompletenessItems);
                    result.ResultData = read.Data;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.DashboardFailed, (int)DefaultNumber.Two, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
