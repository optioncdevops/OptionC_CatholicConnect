namespace CatholicConnect.JobPortal.API.Controllers.Dashboard
{
    /// <summary>
    /// The landing page of each Job Portal role (phase JP9, PHASE.md B1, B2, D9-1, the Donor shape: one controller, one action per role). Every action needs a
    /// Job Portal token; GetPosterDashboard a current Poster (PosterAccessFilter), GetSeekerDashboard a current Job Seeker (SeekerAccessFilter); the procedure
    /// re-reads the role and the unit from the token's account.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the poster dashboard of the signed-in account's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Poster's landing page (B1). Request Flow: DashboardController.GetPosterDashboard() -> DashboardService.GetPosterDashboardAsync() ->
        /// usp_Dashboard_Manage ActionId 1.
        /// </remarks>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [PosterAccess]
        [ActionName(DashboardActionName.GetPosterDashboard)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Dashboard.GetPosterDashboardSummary, Description = JobPortalSwaggerOperationDocs.Dashboard.GetPosterDashboardDescription)]
        public async Task<IActionResult> GetPosterDashboard()
        {
            return ApiResultArgs(await service.GetPosterDashboardAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the seeker dashboard of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Seeker's landing page (B2); the page reads Jobs for You through JobSearch/GetJobsForYou. Request Flow:
        /// DashboardController.GetSeekerDashboard() -> DashboardService.GetSeekerDashboardAsync() -> usp_Dashboard_Manage ActionId 2.
        /// </remarks>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [SeekerAccess]
        [ActionName(DashboardActionName.GetSeekerDashboard)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Dashboard.GetSeekerDashboardSummary, Description = JobPortalSwaggerOperationDocs.Dashboard.GetSeekerDashboardDescription)]
        public async Task<IActionResult> GetSeekerDashboard()
        {
            return ApiResultArgs(await service.GetSeekerDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
