namespace CatholicConnect.JobPortal.API.Controllers.Job
{
    /// <summary>
    /// The jobs of the poster's unit (phase JP1a): the job form options, My Jobs, one job, save, publish, close, reopen, duplicate, delete, and the cover photo and
    /// job-description file. Every action needs a Job Portal token of a current Poster (PosterAccessFilter); each procedure action is scoped to the poster's unit.
    /// </summary>
    [Authorize]
    [PosterAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Job.ControllerDescription)]
    public class JobController(IJobService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the options of the job form: what the poster may hire for and the lookups.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Job and Edit Job. Request Flow: JobController.GetJobOptions() -> JobService.GetJobOptionsAsync().
        /// </remarks>
        /// <returns>The hiring units and the lookups.</returns>
        /// <response code="200">The options.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobOptions)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetJobOptionsSummary, Description = JobPortalSwaggerOperationDocs.Job.GetJobOptionsDescription)]
        public async Task<IActionResult> GetJobOptions()
        {
            return ApiResultArgs(await service.GetJobOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of My Jobs.
        /// </summary>
        /// <remarks>
        /// Purpose: My Jobs. Request Flow: JobController.GetMyJobs() -> JobService.GetMyJobsAsync().
        /// Validation Details: JobQueryDTOValidator (paging, search, a sort column of Title, ClosingDate, State or CreatedAt, a state of 1 to 4).
        /// </remarks>
        /// <param name="query">The paging, search, sort and state filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetMyJobs)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetMyJobsSummary, Description = JobPortalSwaggerOperationDocs.Job.GetMyJobsDescription)]
        public async Task<IActionResult> GetMyJobs([FromQuery] JobQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyJobsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Job and Job Details. Request Flow: JobController.GetJob() -> JobService.GetJobAsync().
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The job.</returns>
        /// <response code="200">The job.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetJobSummary, Description = JobPortalSwaggerOperationDocs.Job.GetJobDescription)]
        public async Task<IActionResult> GetJob([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetJobAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cover photo of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover photo on Edit Job and Job Details. Request Flow: JobController.GetJobCover() -> JobService.GetJobCoverAsync().
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job, or it has no cover photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobCover)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetJobCoverSummary, Description = JobPortalSwaggerOperationDocs.Job.GetJobCoverDescription)]
        public async Task<IActionResult> GetJobCover([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetJobCoverAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the job-description file of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The job-description file on Edit Job and Job Details. Request Flow: JobController.GetJobFile() -> JobService.GetJobFileAsync().
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The PDF, named by its title.</returns>
        /// <response code="200">The PDF.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job, or it has no job-description file.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobFile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetJobFileSummary, Description = JobPortalSwaggerOperationDocs.Job.GetJobFileDescription)]
        public async Task<IActionResult> GetJobFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetJobFileAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the application form of a job of the poster's unit (phase JP1b).
        /// </summary>
        /// <remarks>
        /// Purpose: The Application Form step of Add / Edit Job. Request Flow: JobController.GetJobForm() -> JobService.GetJobFormAsync() -> usp_JobForm_Manage
        /// ActionId 1.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>Whether the form is locked, its questions and their options.</returns>
        /// <response code="200">The form.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobForm)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetJobFormSummary, Description = JobPortalSwaggerOperationDocs.Job.GetJobFormDescription)]
        public async Task<IActionResult> GetJobForm([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetJobFormAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the audience of a job of the poster's unit (phase JP2).
        /// </summary>
        /// <remarks>
        /// Purpose: The Who Can See This Job step of Add / Edit Job, Job Details and Preview. Request Flow: JobController.GetJobAudience() ->
        /// JobService.GetJobAudienceAsync() -> usp_JobAudience_Manage ActionId 1.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>OpenToMovers, AnyPlace and the places (Everyone is one place of kind 0; no audience is an empty list).</returns>
        /// <response code="200">The audience.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetJobAudience)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetJobAudienceSummary, Description = JobPortalSwaggerOperationDocs.Job.GetJobAudienceDescription)]
        public async Task<IActionResult> GetJobAudience([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetJobAudienceAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the places the poster may choose for an audience (phase JP2).
        /// </summary>
        /// <remarks>
        /// Purpose: The place picker of the Who Can See This Job step. Request Flow: JobController.GetAudiencePlaces() -> JobService.GetAudiencePlacesAsync() ->
        /// usp_JobAudience_Manage ActionId 3.
        /// Validation Details: AudiencePlaceQueryDTOValidator (paging, search, a kind of 1 to 3, a diocese above 0 when sent, no sort other than Name).
        /// </remarks>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetAudiencePlaces)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetAudiencePlacesSummary, Description = JobPortalSwaggerOperationDocs.Job.GetAudiencePlacesDescription)]
        public async Task<IActionResult> GetAudiencePlaces([FromQuery] AudiencePlaceQueryDTO query)
        {
            return ApiResultArgs(await service.GetAudiencePlacesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the groups of one kind (ministry bodies or congregations) the poster may choose for an audience (phase JP8).
        /// </summary>
        /// <remarks>
        /// Purpose: The group picker of the Who section of the Who Can See It step (D8-6). Request Flow: JobController.GetAudienceGroups() ->
        /// JobService.GetAudienceGroupsAsync() -> usp_JobAudience_Manage ActionId 4.
        /// Validation Details: AudienceGroupQueryDTOValidator (paging with a page size of at most 50, search, a kind id of 1 to 255, a diocese above 0 when sent, no
        /// sort other than Name).
        /// </remarks>
        /// <param name="query">The kind of group, the optional diocese, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="422">The kind has no choices (a role kind), is inactive or unknown.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(GroupActionName.GetAudienceGroups)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.GetAudienceGroupsSummary, Description = JobPortalSwaggerOperationDocs.Job.GetAudienceGroupsDescription)]
        public async Task<IActionResult> GetAudienceGroups([FromQuery] AudienceGroupQueryDTO query)
        {
            return ApiResultArgs(await service.GetAudienceGroupsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new job as a Draft of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Draft of Add Job. Request Flow: JobController.SaveJob() -> JobService.SaveJobAsync() -> usp_Job_Manage ActionId 1.
        /// Validation Details: JobDTOValidator.
        /// </remarks>
        /// <param name="input">The job fields.</param>
        /// <returns>The new job id.</returns>
        /// <response code="201">Saved; the new job id.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="422">The hiring unit is not allowed, or a chosen option no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.SaveJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.SaveJobSummary, Description = JobPortalSwaggerOperationDocs.Job.SaveJobDescription)]
        public async Task<IActionResult> SaveJob([FromBody] JobDTO input)
        {
            return ApiResultArgs(await service.SaveJobAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Publishes a Draft now or on a later moment, or re-schedules a Scheduled job.
        /// </summary>
        /// <remarks>
        /// Purpose: Publish of Add Job, Edit Job and My Jobs. Request Flow: JobController.PublishJob() -> JobService.PublishJobAsync() -> usp_Job_Manage ActionId 6.
        /// Validation Details: JobPublishDTOValidator.
        /// </remarks>
        /// <param name="input">The job and the publish moment.</param>
        /// <returns>Published or scheduled.</returns>
        /// <response code="200">Published or scheduled.</response>
        /// <response code="400">No job id.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is not a Draft or Scheduled.</response>
        /// <response code="422">The closing date has passed or is before the publish date, or the job has no audience or a place of it can no longer be chosen.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.PublishJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.PublishJobSummary, Description = JobPortalSwaggerOperationDocs.Job.PublishJobDescription)]
        public async Task<IActionResult> PublishJob([FromBody] JobPublishDTO input)
        {
            return ApiResultArgs(await service.PublishJobAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Closes a Scheduled or Open job.
        /// </summary>
        /// <remarks>
        /// Purpose: Close of My Jobs. Request Flow: JobController.CloseJob() -> JobService.CloseJobAsync() -> usp_Job_Manage ActionId 7.
        /// Validation Details: JobIdDTOValidator.
        /// </remarks>
        /// <param name="input">The job.</param>
        /// <returns>Closed.</returns>
        /// <response code="200">Closed.</response>
        /// <response code="400">No job id.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is not Scheduled or Open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.CloseJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.CloseJobSummary, Description = JobPortalSwaggerOperationDocs.Job.CloseJobDescription)]
        public async Task<IActionResult> CloseJob([FromBody] JobIdDTO input)
        {
            return ApiResultArgs(await service.CloseJobAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Reopens a Closed job with a new closing date.
        /// </summary>
        /// <remarks>
        /// Purpose: Reopen of My Jobs. Request Flow: JobController.ReopenJob() -> JobService.ReopenJobAsync() -> usp_Job_Manage ActionId 8.
        /// Validation Details: JobReopenDTOValidator.
        /// </remarks>
        /// <param name="input">The job and the new closing date.</param>
        /// <returns>Reopened.</returns>
        /// <response code="200">Reopened.</response>
        /// <response code="400">No job id, or the closing date is missing or past.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is not Closed.</response>
        /// <response code="422">The closing date has passed, or the job has no audience or a place of it can no longer be chosen.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.ReopenJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.ReopenJobSummary, Description = JobPortalSwaggerOperationDocs.Job.ReopenJobDescription)]
        public async Task<IActionResult> ReopenJob([FromBody] JobReopenDTO input)
        {
            return ApiResultArgs(await service.ReopenJobAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Duplicates a job as a new Draft, with copies of its files.
        /// </summary>
        /// <remarks>
        /// Purpose: Duplicate of My Jobs. Request Flow: JobController.DuplicateJob() -> JobService.DuplicateJobAsync() -> usp_Job_Manage ActionId 9.
        /// Validation Details: JobIdDTOValidator.
        /// </remarks>
        /// <param name="input">The job.</param>
        /// <returns>The new job id.</returns>
        /// <response code="201">Duplicated; the new job id.</response>
        /// <response code="400">No job id.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.DuplicateJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.DuplicateJobSummary, Description = JobPortalSwaggerOperationDocs.Job.DuplicateJobDescription)]
        public async Task<IActionResult> DuplicateJob([FromBody] JobIdDTO input)
        {
            return ApiResultArgs(await service.DuplicateJobAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the cover photo of a job, replacing the one it had.
        /// </summary>
        /// <remarks>
        /// Purpose: Cover Photo of Add Job and Edit Job. Request Flow: JobController.SaveJobCover() -> JobService.SaveJobCoverAsync() -> usp_Job_Manage ActionId 10.
        /// Validation Details: JobCoverDTOValidator (JPEG, PNG or WebP by the first bytes and the extension, at most 2 MB).
        /// </remarks>
        /// <param name="input">The job and the image.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">No job id, or the image is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is Closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.SaveJobCover)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.SaveJobCoverSummary, Description = JobPortalSwaggerOperationDocs.Job.SaveJobCoverDescription)]
        public async Task<IActionResult> SaveJobCover([FromForm] JobCoverDTO input)
        {
            return ApiResultArgs(await service.SaveJobCoverAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the job-description file of a job, replacing the one it had.
        /// </summary>
        /// <remarks>
        /// Purpose: Job Description File of Add Job and Edit Job. Request Flow: JobController.SaveJobFile() -> JobService.SaveJobFileAsync() -> usp_Job_Manage ActionId 11.
        /// Validation Details: JobDescriptionFileDTOValidator (a PDF by the first bytes and the extension, at most 5 MB).
        /// </remarks>
        /// <param name="input">The job and the PDF.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">No job id, or the file is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is Closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.SaveJobFile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.SaveJobFileSummary, Description = JobPortalSwaggerOperationDocs.Job.SaveJobFileDescription)]
        public async Task<IActionResult> SaveJobFile([FromForm] JobDescriptionFileDTO input)
        {
            return ApiResultArgs(await service.SaveJobFileAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a Draft, Scheduled or Open job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Edit Job. Request Flow: JobController.UpdateJob() -> JobService.SaveJobAsync() -> usp_Job_Manage ActionId 2.
        /// Validation Details: JobUpdateDTOValidator.
        /// </remarks>
        /// <param name="input">The job id and fields.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is Closed.</response>
        /// <response code="422">The hiring unit is not allowed, a chosen option no longer exists, or the closing date of a scheduled job is before its publish date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.JobPortal.UpdateJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.UpdateJobSummary, Description = JobPortalSwaggerOperationDocs.Job.UpdateJobDescription)]
        public async Task<IActionResult> UpdateJob([FromBody] JobUpdateDTO input)
        {
            return ApiResultArgs(await service.SaveJobAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the application form of a Draft, Scheduled or Open job of the poster's unit (phase JP1b).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Application Form step of Add / Edit Job. Request Flow: JobController.SaveJobForm() -> JobService.SaveJobFormAsync() ->
        /// usp_JobForm_Manage ActionId 2.
        /// Validation Details: JobFormDTOValidator (at most 20 questions, kinds 1 to 9, texts, options of Yes / No and choice questions, one option not screen-out).
        /// </remarks>
        /// <param name="input">The job id and its questions.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A question is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is Closed, or the form is locked and a locked question was changed or removed.</response>
        /// <response code="413">The body is larger than FormLimits.RequestMaxBytes.</response>
        /// <response code="422">The form breaks a rule checked by the database, or names a question or option of another job.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(FormLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveJobForm)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.SaveJobFormSummary, Description = JobPortalSwaggerOperationDocs.Job.SaveJobFormDescription)]
        public async Task<IActionResult> SaveJobForm([FromBody] JobFormDTO input)
        {
            return ApiResultArgs(await service.SaveJobFormAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the audience of a Draft, Scheduled or Open job of the poster's unit and stores OpenToMovers (phase JP2).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Who Can See This Job step of Add / Edit Job. Request Flow: JobController.SaveJobAudience() -> JobService.SaveJobAudienceAsync() ->
        /// usp_JobAudience_Manage ActionId 2.
        /// Validation Details: JobAudienceDTOValidator (a job id, a place list of at most 50 places, kinds 0 to 3, Everyone alone, each place once; empty means no
        /// audience; phase JP8: a group list that is sent, of at most 20 groups, each once, kind 1 to 255, id 0 or more; empty means no group limit; the version
        /// read by GetJobAudience, script 778).
        /// </remarks>
        /// <param name="input">The job, the flag, its places, its groups and the version read.</param>
        /// <returns>The job id.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The audience is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is Closed, or it changed since its audience was read (the version sent is not the current one).</response>
        /// <response code="413">The body is larger than AudienceLimits.RequestMaxBytes.</response>
        /// <response code="422">A place does not exist, is deleted, or may not be chosen by the poster; or a group may not be chosen by the poster now (phase JP8).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(AudienceLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveJobAudience)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.SaveJobAudienceSummary, Description = JobPortalSwaggerOperationDocs.Job.SaveJobAudienceDescription)]
        public async Task<IActionResult> SaveJobAudience([FromBody] JobAudienceDTO input)
        {
            return ApiResultArgs(await service.SaveJobAudienceAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Draft of the poster's unit and its files.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Jobs. Request Flow: JobController.DeleteJob() -> JobService.DeleteJobAsync() -> usp_Job_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>Deleted.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job in the poster's unit.</response>
        /// <response code="409">The job is not a Draft.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.DeleteJob)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.DeleteJobSummary, Description = JobPortalSwaggerOperationDocs.Job.DeleteJobDescription)]
        public async Task<IActionResult> DeleteJob([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteJobAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the cover photo of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove of the cover photo. Request Flow: JobController.DeleteJobCover() -> JobService.DeleteJobCoverAsync() -> usp_Job_Manage ActionId 10.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>Removed.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job, or it has no cover photo.</response>
        /// <response code="409">The job is Closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.DeleteJobCover)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.DeleteJobCoverSummary, Description = JobPortalSwaggerOperationDocs.Job.DeleteJobCoverDescription)]
        public async Task<IActionResult> DeleteJobCover([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteJobCoverAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the job-description file of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove of the job-description file. Request Flow: JobController.DeleteJobFile() -> JobService.DeleteJobFileAsync() -> usp_Job_Manage ActionId 11.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>Removed.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such job, or it has no job-description file.</response>
        /// <response code="409">The job is Closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.DeleteJobFile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Job.DeleteJobFileSummary, Description = JobPortalSwaggerOperationDocs.Job.DeleteJobFileDescription)]
        public async Task<IActionResult> DeleteJobFile([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteJobFileAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
