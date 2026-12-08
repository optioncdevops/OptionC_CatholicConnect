namespace CatholicConnect.JobPortal.API.Controllers.JobSearch
{
    /// <summary>
    /// Find Jobs, the job page and the employer page of the signed-in Job Seeker (phase JP4, PHASE.md D4-1 to D4-4). Every action needs a Job Portal token of a
    /// current Job Seeker (SeekerAccessFilter); every job read is limited to the jobs the seeker may see (JobPortal.fn_VisibleJob), so a job or an employer out of
    /// reach answers 404.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.JobSearch.ControllerDescription)]
    public class JobSearchController(IJobSearchService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the filter choices of Find Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: The filter panel of Find Jobs. Request Flow: JobSearchController.GetJobFilters() -> JobSearchService.GetJobFiltersAsync() -> usp_JobSearch_Manage ActionId 1.
        /// </remarks>
        /// <returns>The categories, employment types, workplace types and dioceses.</returns>
        /// <response code="200">The choices.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobFilters)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetJobFiltersSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetJobFiltersDescription)]
        public async Task<IActionResult> GetJobFilters()
        {
            return ApiResultArgs(await service.GetJobFiltersAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of Find Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: Find Jobs. Request Flow: JobSearchController.FindJobs() -> JobSearchService.FindJobsAsync() -> usp_JobSearch_Manage ActionId 2.
        /// Validation Details: FindJobsQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The search, the filters (the id lists as repeated query names), the paging and the sort.</param>
        /// <returns>The page of job cards.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A paging value, the search, the sort or a filter is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.FindJobs)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.FindJobsSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.FindJobsDescription)]
        public async Task<IActionResult> FindJobs([FromQuery] FindJobsQueryDTO query)
        {
            return ApiResultArgs(await service.FindJobsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the job page of a visible job and records Recently Viewed.
        /// </summary>
        /// <remarks>
        /// Purpose: The job page (also the shared link). Request Flow: JobSearchController.GetJobDetail() -> JobSearchService.GetJobDetailAsync() -> usp_JobSearch_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The job page.</returns>
        /// <response code="200">The job page.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job does not exist, is not open or is not visible to the seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobDetail)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetJobDetailSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetJobDetailDescription)]
        public async Task<IActionResult> GetJobDetail([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetJobDetailAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cover photo of a visible job.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover on the card and the job page. Request Flow: JobSearchController.GetJobCover() -> JobSearchService.GetJobCoverAsync() -> usp_JobSearch_Manage ActionId 6.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job is out of reach, or it has no cover.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobCover)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetJobCoverSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetJobCoverDescription)]
        public async Task<IActionResult> GetJobCover([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetJobCoverAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the job-description file of a visible job.
        /// </summary>
        /// <remarks>
        /// Purpose: The job-description download. Request Flow: JobSearchController.GetJobDescriptionFile() -> JobSearchService.GetJobDescriptionFileAsync() ->
        /// usp_JobSearch_Manage ActionId 6.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The PDF.</returns>
        /// <response code="200">The PDF.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job is out of reach, or it has no file.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobDescriptionFile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetJobDescriptionFileSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetJobDescriptionFileDescription)]
        public async Task<IActionResult> GetJobDescriptionFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetJobDescriptionFileAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns an employer that has a job the seeker may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The employer page. Request Flow: JobSearchController.GetEmployer() -> JobSearchService.GetEmployerAsync() -> usp_JobSearch_Manage ActionId 4.
        /// Validation Details: EmployerKeyDTOValidator.
        /// </remarks>
        /// <param name="key">The posting unit (unitKind, unitId).</param>
        /// <returns>The employer.</returns>
        /// <response code="200">The employer.</response>
        /// <response code="400">The keys are not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The unit has no job the seeker may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetEmployer)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetEmployerSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetEmployerDescription)]
        public async Task<IActionResult> GetEmployer([FromQuery] EmployerKeyDTO key)
        {
            return ApiResultArgs(await service.GetEmployerAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the jobs of an employer the seeker may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The jobs of the employer page. Request Flow: JobSearchController.GetEmployerJobs() -> JobSearchService.GetEmployerJobsAsync() -> usp_JobSearch_Manage ActionId 5.
        /// Validation Details: EmployerJobsQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The posting unit and the paging.</param>
        /// <returns>The page of job cards.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The keys or the paging are not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetEmployerJobs)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetEmployerJobsSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetEmployerJobsDescription)]
        public async Task<IActionResult> GetEmployerJobs([FromQuery] EmployerJobsQueryDTO query)
        {
            return ApiResultArgs(await service.GetEmployerJobsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of an employer that has a job the seeker may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The employer logo. Request Flow: JobSearchController.GetEmployerLogo() -> JobSearchService.GetEmployerLogoAsync() -> usp_JobSearch_Manage ActionId 7.
        /// Validation Details: EmployerKeyDTOValidator.
        /// </remarks>
        /// <param name="key">The posting unit (unitKind, unitId).</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="400">The keys are not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The unit has no job the seeker may see, or no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetEmployerLogo)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetEmployerLogoSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetEmployerLogoDescription)]
        public async Task<IActionResult> GetEmployerLogo([FromQuery] EmployerKeyDTO key)
        {
            return ApiFileResultArgs(await service.GetEmployerLogoAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of Jobs for You.
        /// </summary>
        /// <remarks>
        /// Purpose: Jobs for You (phase JP6, A4, D6-11). Request Flow: JobSearchController.GetJobsForYou() -> JobSearchService.GetJobsForYouAsync() ->
        /// usp_JobForYou_Manage ActionId 1. Validation Details: SeekerPageQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The paging (no search or sort: the order is the ranking).</param>
        /// <returns>hasSignals and the page of ranked job cards with their reasons.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(AlertActionName.GetJobsForYou)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobSearch.GetJobsForYouSummary, Description = JobPortalSwaggerOperationDocs.JobSearch.GetJobsForYouDescription)]
        public async Task<IActionResult> GetJobsForYou([FromQuery] SeekerPageQueryDTO query)
        {
            return ApiResultArgs(await service.GetJobsForYouAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
