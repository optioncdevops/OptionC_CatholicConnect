namespace CatholicConnect.JobPortal.API.Controllers.JobAlert
{
    /// <summary>
    /// The job alerts of the signed-in Job Seeker and the jobs each alert found (phase JP6, PHASE.md A1, A3, D6-1 to D6-4). Every action needs a Job Portal
    /// token of a current Job Seeker (SeekerAccessFilter); the procedure checks the account again, reaches only the account's own alerts (another account's alert
    /// is 404) and lists only the jobs the seeker may see now.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.JobAlert.ControllerDescription)]
    public class JobAlertController(IJobAlertService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Alerts page (A1). Request Flow: JobAlertController.GetJobAlerts() -> JobAlertService.GetJobAlertsAsync() -> usp_JobAlert_Manage ActionId 5.
        /// </remarks>
        /// <returns>The alerts, newest first.</returns>
        /// <response code="200">The alerts.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(AlertActionName.GetJobAlerts)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.GetJobAlertsSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.GetJobAlertsDescription)]
        public async Task<IActionResult> GetJobAlerts()
        {
            return ApiResultArgs(await service.GetJobAlertsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one alert of the seeker with its filters as ids.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Alert form (A1). Request Flow: JobAlertController.GetJobAlert() -> JobAlertService.GetJobAlertAsync() -> usp_JobAlert_Manage ActionId 4.
        /// </remarks>
        /// <param name="id">The alert id.</param>
        /// <returns>The alert.</returns>
        /// <response code="200">The alert.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such alert of the seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(AlertActionName.GetJobAlert)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.GetJobAlertSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.GetJobAlertDescription)]
        public async Task<IActionResult> GetJobAlert([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetJobAlertAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the jobs an alert of the seeker found that are visible now, and marks the alert's notices read.
        /// </summary>
        /// <remarks>
        /// Purpose: Alert Jobs (A3). Request Flow: JobAlertController.GetJobAlertJobs() -> JobAlertService.GetJobAlertJobsAsync() -> usp_JobAlert_Manage ActionId 7.
        /// Validation Details: JobAlertJobsQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The alert (id) and the paging.</param>
        /// <returns>The alert and the page.</returns>
        /// <response code="200">The alert and the page.</response>
        /// <response code="400">The id or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such alert of the seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(AlertActionName.GetJobAlertJobs)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.GetJobAlertJobsSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.GetJobAlertJobsDescription)]
        public async Task<IActionResult> GetJobAlertJobs([FromQuery] JobAlertJobsQueryDTO query)
        {
            return ApiResultArgs(await service.GetJobAlertJobsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Alert and Save As Alert (A1). Request Flow: JobAlertController.AddJobAlert() -> JobAlertService.AddJobAlertAsync() -> usp_JobAlert_Manage
        /// ActionId 1. Validation Details: JobAlertDTOValidator; the body is at most 16 KB.
        /// </remarks>
        /// <param name="input">The name, the frequency and the filters.</param>
        /// <returns>The new id.</returns>
        /// <response code="201">Saved; the new id.</response>
        /// <response code="400">A value is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="409">The seeker already has an alert with this name.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="422">A filter is not valid, or the seeker has 10 alerts.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(JobAlertLimits.RequestMaxBytes)]
        [ActionName(AlertActionName.AddJobAlert)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.AddJobAlertSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.AddJobAlertDescription)]
        public async Task<IActionResult> AddJobAlert([FromBody] JobAlertDTO input)
        {
            return ApiResultArgs(await service.AddJobAlertAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Alert (A1). Request Flow: JobAlertController.UpdateJobAlert() -> JobAlertService.UpdateJobAlertAsync() -> usp_JobAlert_Manage ActionId 2.
        /// Validation Details: JobAlertUpdateDTOValidator; the body is at most 16 KB.
        /// </remarks>
        /// <param name="input">The alert id, the name, the frequency and the filters.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such alert of the seeker.</response>
        /// <response code="409">The seeker already has another alert with this name.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="422">A filter is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(JobAlertLimits.RequestMaxBytes)]
        [ActionName(AlertActionName.UpdateJobAlert)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.UpdateJobAlertSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.UpdateJobAlertDescription)]
        public async Task<IActionResult> UpdateJobAlert([FromBody] JobAlertUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateJobAlertAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Pauses or resumes an alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Pause and Resume (A1, D6-4). Request Flow: JobAlertController.SetJobAlertPaused() -> JobAlertService.SetJobAlertPausedAsync() ->
        /// usp_JobAlert_Manage ActionId 6. Validation Details: JobAlertPauseDTOValidator; the body is at most 16 KB.
        /// </remarks>
        /// <param name="input">The alert id and the pause flag.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Paused or resumed.</response>
        /// <response code="400">The id is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such alert of the seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(JobAlertLimits.RequestMaxBytes)]
        [ActionName(AlertActionName.SetJobAlertPaused)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.SetJobAlertPausedSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.SetJobAlertPausedDescription)]
        public async Task<IActionResult> SetJobAlertPaused([FromBody] JobAlertPauseDTO input)
        {
            return ApiResultArgs(await service.SetJobAlertPausedAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an alert of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete (A1). Request Flow: JobAlertController.DeleteJobAlert() -> JobAlertService.DeleteJobAlertAsync() -> usp_JobAlert_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The alert id.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such alert of the seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(AlertActionName.DeleteJobAlert)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.JobAlert.DeleteJobAlertSummary, Description = JobPortalSwaggerOperationDocs.JobAlert.DeleteJobAlertDescription)]
        public async Task<IActionResult> DeleteJobAlert([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteJobAlertAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
