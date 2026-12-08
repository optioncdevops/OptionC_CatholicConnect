namespace CatholicConnect.JobPortal.API.Controllers.Applicant
{
    /// <summary>
    /// The poster's side of the applications of the jobs of the unit (phase JP5, PHASE.md F1 to F5, D5-1 to D5-15). Every action needs a Job Portal token of a
    /// current Poster (PosterAccessFilter), and every procedure re-reads the unit from the token's account: an application, file or interview of another unit
    /// answers 404.
    /// </summary>
    [Authorize]
    [PosterAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Applicant.ControllerDescription)]
    public class ApplicantController(IApplicantService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the job and the count of each status of its applications.
        /// </summary>
        /// <remarks>
        /// Purpose: The status tabs of Applicants and the count on Job Details (D5-3). Request Flow: ApplicantController.GetApplicantCounts() -> ApplicantService.GetApplicantCountsAsync() -> usp_Applicant_Manage ActionId 3.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The job is not of the unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetApplicantCounts)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.GetApplicantCountsSummary, Description = JobPortalSwaggerOperationDocs.Applicant.GetApplicantCountsDescription)]
        public async Task<IActionResult> GetApplicantCounts([FromQuery] int jobId)
        {
            return ApiResultArgs(await service.GetApplicantCountsAsync(jobId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the applicants of a job of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Applicants page (D5-3). Request Flow: ApplicantController.GetApplicants() -> ApplicantService.GetApplicantsAsync() -> usp_Applicant_Manage ActionId 5.
        /// Validation Details: ApplicantQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The job is not of the unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetApplicants)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.GetApplicantsSummary, Description = JobPortalSwaggerOperationDocs.Applicant.GetApplicantsDescription)]
        public async Task<IActionResult> GetApplicants([FromQuery] ApplicantQueryDTO query)
        {
            return ApiResultArgs(await service.GetApplicantsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one applicant of the unit and marks it viewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Applicant Details (D5-4, D5-15). Request Flow: ApplicantController.GetApplicant() -> ApplicantService.GetApplicantAsync() -> usp_Applicant_Manage ActionId 4.
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>The applicant.</returns>
        /// <response code="200">The applicant.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The application is not of the unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetApplicant)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.GetApplicantSummary, Description = JobPortalSwaggerOperationDocs.Applicant.GetApplicantDescription)]
        public async Task<IActionResult> GetApplicant([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetApplicantAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the résumé or a file answer of an applicant of the unit as an attachment.
        /// </summary>
        /// <remarks>
        /// Purpose: Download on Applicant Details (D5-13). The answer is the file with X-Content-Type-Options nosniff (ApiFileResultArgs). Request Flow: ApplicantController.GetApplicantFile() -> ApplicantService.GetApplicantFileAsync() -> usp_Applicant_Manage ActionId 6.
        /// </remarks>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The file is out of reach, the application was withdrawn, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetApplicantFile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.GetApplicantFileSummary, Description = JobPortalSwaggerOperationDocs.Applicant.GetApplicantFileDescription)]
        public async Task<IActionResult> GetApplicantFile([FromQuery] int applicationId, [FromQuery] int fileId)
        {
            return ApiFileResultArgs(await service.GetApplicantFileAsync(applicationId, fileId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the messages of an application of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on Applicant Details (D5-8). Request Flow: ApplicantController.GetApplicantMessages() -> ApplicantService.GetApplicantMessagesAsync() -> usp_ApplicationMessage_Manage ActionId 2.
        /// Validation Details: MessageQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The application and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The application is not of the unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetApplicantMessages)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.GetApplicantMessagesSummary, Description = JobPortalSwaggerOperationDocs.Applicant.GetApplicantMessagesDescription)]
        public async Task<IActionResult> GetApplicantMessages([FromQuery] MessageQueryDTO query)
        {
            return ApiResultArgs(await service.GetApplicantMessagesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a private note of the unit to an application.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Note on Applicant Details (D5-7). Request Flow: ApplicantController.AddApplicantNote() -> ApplicantService.AddApplicantNoteAsync() -> usp_Applicant_Manage ActionId 1.
        /// Validation Details: ApplicantNoteDTOValidator.
        /// </remarks>
        /// <param name="input">The application and the note.</param>
        /// <returns>Added, with the new id.</returns>
        /// <response code="201">Added, with the new id.</response>
        /// <response code="400">The note is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The application is not of the unit.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="422">The note breaks a rule, or the application has 200 notes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.AddApplicantNote)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.AddApplicantNoteSummary, Description = JobPortalSwaggerOperationDocs.Applicant.AddApplicantNoteDescription)]
        public async Task<IActionResult> AddApplicantNote([FromBody] ApplicantNoteDTO input)
        {
            return ApiResultArgs(await service.AddApplicantNoteAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sends a message of the employer on an application of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on Applicant Details (D5-8). Request Flow: ApplicantController.SendApplicantMessage() -> ApplicantService.SendApplicantMessageAsync() -> usp_ApplicationMessage_Manage ActionId 1.
        /// Validation Details: MessageDTOValidator.
        /// </remarks>
        /// <param name="input">The application and the body.</param>
        /// <returns>Sent, with the new id.</returns>
        /// <response code="201">Sent, with the new id.</response>
        /// <response code="400">The body is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The application is not of the unit.</response>
        /// <response code="409">The application was withdrawn.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="429">Too many messages in the last hour.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.SendApplicantMessage)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.SendApplicantMessageSummary, Description = JobPortalSwaggerOperationDocs.Applicant.SendApplicantMessageDescription)]
        public async Task<IActionResult> SendApplicantMessage([FromBody] MessageDTO input)
        {
            return ApiResultArgs(await service.SendApplicantMessageAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Proposes an interview on a Shortlisted application of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Interview on Applicant Details (D5-9, D5-10). Request Flow: ApplicantController.ProposeInterview() -> ApplicantService.ProposeInterviewAsync() -> usp_Interview_Manage ActionId 1.
        /// Validation Details: InterviewDTOValidator.
        /// </remarks>
        /// <param name="input">The application and the interview.</param>
        /// <returns>Proposed, with the new id.</returns>
        /// <response code="201">Proposed, with the new id.</response>
        /// <response code="400">A value is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The application is not of the unit.</response>
        /// <response code="409">Not Shortlisted, withdrawn, or a proposal is waiting.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="422">A value breaks a rule, or the application has 20 interviews.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.ProposeInterview)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.ProposeInterviewSummary, Description = JobPortalSwaggerOperationDocs.Applicant.ProposeInterviewDescription)]
        public async Task<IActionResult> ProposeInterview([FromBody] InterviewDTO input)
        {
            return ApiResultArgs(await service.ProposeInterviewAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the status of an application of the unit against the status the poster saw.
        /// </summary>
        /// <remarks>
        /// Purpose: Shortlist, Select, Not Selected and Move Back To Shortlisted (D5-5, D5-6). Request Flow: ApplicantController.ChangeApplicantStatus() -> ApplicantService.ChangeApplicantStatusAsync() -> usp_Applicant_Manage ActionId 2.
        /// Validation Details: ApplicantStatusDTOValidator.
        /// </remarks>
        /// <param name="input">The application, the expected and the new status, the optional note.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The application is not of the unit.</response>
        /// <response code="409">The status changed, the application was withdrawn, or the change is not allowed.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="422">The note breaks a rule, or the application has 200 notes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.ChangeApplicantStatus)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.ChangeApplicantStatusSummary, Description = JobPortalSwaggerOperationDocs.Applicant.ChangeApplicantStatusDescription)]
        public async Task<IActionResult> ChangeApplicantStatus([FromBody] ApplicantStatusDTO input)
        {
            return ApiResultArgs(await service.ChangeApplicantStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Cancels an interview of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Cancel Interview on Applicant Details (D5-9, D5-10). Request Flow: ApplicantController.CancelInterview() -> ApplicantService.CancelInterviewAsync() -> usp_Interview_Manage ActionId 3.
        /// Validation Details: InterviewCancelDTOValidator.
        /// </remarks>
        /// <param name="input">The interview and the optional note.</param>
        /// <returns>Cancelled.</returns>
        /// <response code="200">Cancelled.</response>
        /// <response code="400">A value is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The interview is not of the unit.</response>
        /// <response code="409">The interview can no longer be cancelled.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(HiringLimits.RequestMaxBytes)]
        [ActionName(HiringActionName.CancelInterview)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Applicant.CancelInterviewSummary, Description = JobPortalSwaggerOperationDocs.Applicant.CancelInterviewDescription)]
        public async Task<IActionResult> CancelInterview([FromBody] InterviewCancelDTO input)
        {
            return ApiResultArgs(await service.CancelInterviewAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
