namespace CatholicConnect.JobPortal.API.Controllers.SavedJob
{
    /// <summary>
    /// Saved Jobs and Recently Viewed of the signed-in Job Seeker (phase JP4, PHASE.md D4-5, D4-6). Every action needs a Job Portal token of a current Job Seeker
    /// (SeekerAccessFilter); the lists show only the jobs the seeker may see now.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.SavedJob.ControllerDescription)]
    public class SavedJobController(ISavedJobService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of Saved Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: Saved Jobs. Request Flow: SavedJobController.GetSavedJobs() -> SavedJobService.GetSavedJobsAsync() -> usp_SavedJob_Manage ActionId 3.
        /// Validation Details: SeekerPageQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page of saved job cards.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetSavedJobs)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.SavedJob.GetSavedJobsSummary, Description = JobPortalSwaggerOperationDocs.SavedJob.GetSavedJobsDescription)]
        public async Task<IActionResult> GetSavedJobs([FromQuery] SeekerPageQueryDTO query)
        {
            return ApiResultArgs(await service.GetSavedJobsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of Recently Viewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Recently Viewed. Request Flow: SavedJobController.GetRecentlyViewed() -> SavedJobService.GetRecentlyViewedAsync() -> usp_SavedJob_Manage ActionId 4.
        /// Validation Details: SeekerPageQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page of viewed job cards.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetRecentlyViewed)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.SavedJob.GetRecentlyViewedSummary, Description = JobPortalSwaggerOperationDocs.SavedJob.GetRecentlyViewedDescription)]
        public async Task<IActionResult> GetRecentlyViewed([FromQuery] SeekerPageQueryDTO query)
        {
            return ApiResultArgs(await service.GetRecentlyViewedAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a visible job.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save toggle. Request Flow: SavedJobController.SaveJob() -> SavedJobService.SaveJobAsync() -> usp_SavedJob_Manage ActionId 1.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved (also when it was saved already).</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job is out of reach.</response>
        /// <response code="422">The account already keeps 200 saved jobs.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.JobPortal.SaveJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.SavedJob.SaveJobSummary, Description = JobPortalSwaggerOperationDocs.SavedJob.SaveJobDescription)]
        public async Task<IActionResult> SaveJob([FromQuery] int jobId)
        {
            return ApiResultArgs(await service.SaveJobAsync(jobId), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unsaves a job.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save toggle and Saved Jobs. Request Flow: SavedJobController.UnsaveJob() -> SavedJobService.UnsaveJobAsync() -> usp_SavedJob_Manage ActionId 2.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>Removed.</returns>
        /// <response code="200">Removed (also when it was not saved).</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.UnsaveJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.SavedJob.UnsaveJobSummary, Description = JobPortalSwaggerOperationDocs.SavedJob.UnsaveJobDescription)]
        public async Task<IActionResult> UnsaveJob([FromQuery] int jobId)
        {
            return ApiResultArgs(await service.UnsaveJobAsync(jobId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
