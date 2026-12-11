namespace CatholicConnect.JobPortal.API.Controllers.Application
{
    /// <summary>
    /// Easy Apply, Apply on the employer's website and My Applications of the signed-in Job Seeker (phase JP4, PHASE.md D4-8 to D4-12). Every action needs a Job
    /// Portal token of a current Job Seeker (SeekerAccessFilter). The files of an application are stored under Doc_BasePath\Applications.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Application.ControllerDescription)]
    public class ApplicationController(IApplicationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the apply form of a visible job applied to in Job Portal.
        /// </summary>
        /// <remarks>
        /// Purpose: The Apply page. Request Flow: ApplicationController.GetApplyForm() -> ApplicationService.GetApplyFormAsync() -> usp_Application_Manage ActionId 3.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job is out of reach, or it is applied to on the employer's website.</response>
        /// <response code="409">The seeker already applied to the job (also when the application was withdrawn).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetApplyForm)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.GetApplyFormSummary, Description = JobPortalSwaggerOperationDocs.Application.GetApplyFormDescription)]
        public async Task<IActionResult> GetApplyForm([FromQuery] int jobId)
        {
            return ApiResultArgs(await service.GetApplyFormAsync(jobId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of My Applications.
        /// </summary>
        /// <remarks>
        /// Purpose: My Applications. Request Flow: ApplicationController.GetMyApplications() -> ApplicationService.GetMyApplicationsAsync() -> usp_Application_Manage ActionId 5.
        /// Validation Details: MyApplicationsQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The status filter and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging or the status is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetMyApplications)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.GetMyApplicationsSummary, Description = JobPortalSwaggerOperationDocs.Application.GetMyApplicationsDescription)]
        public async Task<IActionResult> GetMyApplications([FromQuery] MyApplicationsQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyApplicationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one application of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: The application detail. Request Flow: ApplicationController.GetMyApplication() -> ApplicationService.GetMyApplicationAsync() -> usp_Application_Manage ActionId 4.
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>The application.</returns>
        /// <response code="200">The application.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such application of the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetMyApplication)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.GetMyApplicationSummary, Description = JobPortalSwaggerOperationDocs.Application.GetMyApplicationDescription)]
        public async Task<IActionResult> GetMyApplication([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMyApplicationAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the messages of the seeker's application.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on My Application (phase JP5, D5-8). Request Flow: ApplicationController.GetApplicationMessages() -> ApplicationService.GetApplicationMessagesAsync() -> usp_ApplicationMessage_Manage ActionId 2.
        /// Validation Details: MessageQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The application and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such application of the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetApplicationMessages)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.GetApplicationMessagesSummary, Description = JobPortalSwaggerOperationDocs.Application.GetApplicationMessagesDescription)]
        public async Task<IActionResult> GetApplicationMessages([FromQuery] MessageQueryDTO query)
        {
            return ApiResultArgs(await service.GetApplicationMessagesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends an application.
        /// </summary>
        /// <remarks>
        /// Purpose: Easy Apply. Request Flow: ApplicationController.Apply() -> ApplicationService.ApplyAsync() -> usp_Application_Manage ActionId 1.
        /// Validation Details: ApplyDTOValidator (the shapes); the size and the type by content of every file are checked by the service; the answers against the
        /// job's questions by the procedure.
        /// </remarks>
        /// <param name="input">The multipart input: jobId, resumeId or resumeFile, coverLetter, answers (JSON), answerFiles with answerFileQuestionIds.</param>
        /// <returns>The new application id.</returns>
        /// <response code="201">Sent, with the new id.</response>
        /// <response code="400">A shape is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job is out of reach, or the library résumé is not the account's.</response>
        /// <response code="409">The seeker already applied to the job.</response>
        /// <response code="413">A file is larger than 5 MB, or the request larger than 50 MB.</response>
        /// <response code="415">A file is not a PDF, DOC or DOCX by its content.</response>
        /// <response code="422">The answers, the résumé or the cover letter break a rule of the job.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(ApplicationLimits.RequestMaxBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = ApplicationLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.Apply)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.ApplySummary, Description = JobPortalSwaggerOperationDocs.Application.ApplyDescription)]
        public async Task<IActionResult> Apply([FromForm] ApplyDTO input)
        {
            return ApiResultArgs(await service.ApplyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Records a click on the employer's link and returns the link.
        /// </summary>
        /// <remarks>
        /// Purpose: Apply on Website (the leaving notice). Request Flow: ApplicationController.OpenExternalLink() -> ApplicationService.OpenExternalLinkAsync() ->
        /// usp_ExternalApply_Manage ActionId 1.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The link.</returns>
        /// <response code="200">The link.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The job is out of reach, or it is applied to in Job Portal.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.OpenExternalLink)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.OpenExternalLinkSummary, Description = JobPortalSwaggerOperationDocs.Application.OpenExternalLinkDescription)]
        public async Task<IActionResult> OpenExternalLink([FromQuery] int jobId)
        {
            return ApiResultArgs(await service.OpenExternalLinkAsync(jobId), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sends a message of the seeker on the own application.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on My Application (phase JP5, D5-8). Request Flow: ApplicationController.SendApplicationMessage() -> ApplicationService.SendApplicationMessageAsync() -> usp_ApplicationMessage_Manage ActionId 1.
        /// Validation Details: MessageDTOValidator.
        /// </remarks>
        /// <param name="input">The application and the body.</param>
        /// <returns>Sent, with the new id.</returns>
        /// <response code="201">Sent, with the new id.</response>
        /// <response code="400">The body is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such application of the account.</response>
        /// <response code="409">The application was withdrawn, or wait for a reply.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="429">Too many messages in the last hour.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.SendApplicationMessage)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.SendApplicationMessageSummary, Description = JobPortalSwaggerOperationDocs.Application.SendApplicationMessageDescription)]
        public async Task<IActionResult> SendApplicationMessage([FromBody] MessageDTO input)
        {
            return ApiResultArgs(await service.SendApplicationMessageAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets or clears "I applied".
        /// </summary>
        /// <remarks>
        /// Purpose: "I Applied" on the job page. Request Flow: ApplicationController.MarkExternalApplied() -> ApplicationService.MarkExternalAppliedAsync() ->
        /// usp_ExternalApply_Manage ActionId 2.
        /// Validation Details: MarkExternalAppliedDTOValidator.
        /// </remarks>
        /// <param name="input">The job and the mark.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No job id.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="409">The employer's link was not opened before.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ApplicationLimits.MarkRequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.MarkExternalApplied)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.MarkExternalAppliedSummary, Description = JobPortalSwaggerOperationDocs.Application.MarkExternalAppliedDescription)]
        public async Task<IActionResult> MarkExternalApplied([FromBody] MarkExternalAppliedDTO input)
        {
            return ApiResultArgs(await service.MarkExternalAppliedAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Withdraws an application.
        /// </summary>
        /// <remarks>
        /// Purpose: Withdraw on the application detail. Request Flow: ApplicationController.WithdrawApplication() -> ApplicationService.WithdrawApplicationAsync() ->
        /// usp_Application_Manage ActionId 2.
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>Withdrawn.</returns>
        /// <response code="200">Withdrawn.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such application of the account.</response>
        /// <response code="409">The status is no longer Applied or Shortlisted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.JobPortal.WithdrawApplication)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.WithdrawApplicationSummary, Description = JobPortalSwaggerOperationDocs.Application.WithdrawApplicationDescription)]
        public async Task<IActionResult> WithdrawApplication([FromQuery] int id)
        {
            return ApiResultArgs(await service.WithdrawApplicationAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Accepts an interview proposal.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept on My Application (phase JP5, D5-9, D5-10). Request Flow: ApplicationController.AcceptInterview() -> ApplicationService.AcceptInterviewAsync() -> usp_Interview_Manage ActionId 2.
        /// </remarks>
        /// <param name="id">The interview id.</param>
        /// <returns>Accepted.</returns>
        /// <response code="200">Accepted.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such interview of the account.</response>
        /// <response code="409">The interview can no longer be answered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(HiringActionName.AcceptInterview)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.AcceptInterviewSummary, Description = JobPortalSwaggerOperationDocs.Application.AcceptInterviewDescription)]
        public async Task<IActionResult> AcceptInterview([FromQuery] int id)
        {
            return ApiResultArgs(await service.AcceptInterviewAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Asks for another interview time.
        /// </summary>
        /// <remarks>
        /// Purpose: Ask For Another Time on My Application (phase JP5, D5-9, D5-10). Request Flow: ApplicationController.AskAnotherTime() -> ApplicationService.AskAnotherTimeAsync() -> usp_Interview_Manage ActionId 2.
        /// Validation Details: InterviewAnswerDTOValidator.
        /// </remarks>
        /// <param name="input">The interview and the times that suit the seeker.</param>
        /// <returns>Sent.</returns>
        /// <response code="200">Sent.</response>
        /// <response code="400">The note is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such interview of the account.</response>
        /// <response code="409">The interview can no longer be answered.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.AskAnotherTime)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Application.AskAnotherTimeSummary, Description = JobPortalSwaggerOperationDocs.Application.AskAnotherTimeDescription)]
        public async Task<IActionResult> AskAnotherTime([FromBody] InterviewAnswerDTO input)
        {
            return ApiResultArgs(await service.AskAnotherTimeAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
