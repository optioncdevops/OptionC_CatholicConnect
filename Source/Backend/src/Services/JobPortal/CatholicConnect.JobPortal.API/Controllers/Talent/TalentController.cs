namespace CatholicConnect.JobPortal.API.Controllers.Talent
{
    /// <summary>
    /// The poster's side of Talent Search and the invitations to apply (phase JP7, PHASE.md T1 to T4, D7-1 to D7-13). Every action needs a Job Portal token of a
    /// current Poster (PosterAccessFilter); every procedure re-reads the unit from the token's account and decides the reach, so a person the unit cannot reach
    /// answers 404 "Profile not found." and another unit's invitation 404 "Invitation not found.". The search, the profile, the invite form and the invite are
    /// also rate limited per account (PublicRateLimit.TalentPolicy, D7-9).
    /// </summary>
    [Authorize]
    [PosterAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Talent.ControllerDescription)]
    public class TalentController(ITalentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the filters of Talent Search.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters of Talent Search (T1). Request Flow: TalentController.GetTalentFilters() -> TalentService.GetTalentFiltersAsync() -> usp_TalentSearch_Manage ActionId 1.
        /// </remarks>
        /// <returns>The filters.</returns>
        /// <response code="200">The filters.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.GetTalentFilters)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.GetTalentFiltersSummary, Description = JobPortalSwaggerOperationDocs.Talent.GetTalentFiltersDescription)]
        public async Task<IActionResult> GetTalentFilters()
        {
            return ApiResultArgs(await service.GetTalentFiltersAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the Open to Work adults in the unit's reach.
        /// </summary>
        /// <remarks>
        /// Purpose: Talent Search (T1, D7-4). Request Flow: TalentController.SearchTalent() -> TalentService.SearchTalentAsync() -> usp_TalentSearch_Manage ActionId 2.
        /// Validation Details: TalentQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The keywords, the filters, the sort and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="422">The poster may not choose the place, or a filter id does not exist.</response>
        /// <response code="429">Too many Talent Search calls of the account in a minute.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.SearchTalent)]
        [EnableRateLimiting(PublicRateLimit.TalentPolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.SearchTalentSummary, Description = JobPortalSwaggerOperationDocs.Talent.SearchTalentDescription)]
        public async Task<IActionResult> SearchTalent([FromQuery] TalentQueryDTO query)
        {
            return ApiResultArgs(await service.SearchTalentAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the live profile of one person in reach, without contact details, and records the opening.
        /// </summary>
        /// <remarks>
        /// Purpose: The talent profile (T2, D7-5, D7-9). Request Flow: TalentController.GetTalentProfile() -> TalentService.GetTalentProfileAsync() -> usp_TalentSearch_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The person's account id.</param>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The person is not in the unit's reach.</response>
        /// <response code="429">Too many profiles opened today by the account or by its employer unit, or too many calls in a minute.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.GetTalentProfile)]
        [EnableRateLimiting(PublicRateLimit.TalentPolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.GetTalentProfileSummary, Description = JobPortalSwaggerOperationDocs.Talent.GetTalentProfileDescription)]
        public async Task<IActionResult> GetTalentProfile([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetTalentProfileAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the invite form of one person in reach.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite To Apply (T3). Request Flow: TalentController.GetInviteJobs() -> TalentService.GetInviteJobsAsync() -> usp_Invitation_Manage ActionId 4.
        /// Validation Details: TalentInviteJobQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The person, the title search and the paging.</param>
        /// <returns>The person's name and one page of the unit's Open jobs.</returns>
        /// <response code="200">The form.</response>
        /// <response code="400">The person id, the search or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The person is not in the unit's reach.</response>
        /// <response code="429">Too many Talent Search calls of the account in a minute.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.GetInviteJobs)]
        [EnableRateLimiting(PublicRateLimit.TalentPolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.GetInviteJobsSummary, Description = JobPortalSwaggerOperationDocs.Talent.GetInviteJobsDescription)]
        public async Task<IActionResult> GetInviteJobs([FromQuery] TalentInviteJobQueryDTO query)
        {
            return ApiResultArgs(await service.GetInviteJobsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the unit's invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: Sent Invitations (T4, D7-12). Request Flow: TalentController.GetSentInvitations() -> TalentService.GetSentInvitationsAsync() -> usp_Invitation_Manage ActionId 5.
        /// Validation Details: TalentSentInvitationQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The job, the status, the search, the sort and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.GetSentInvitations)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.GetSentInvitationsSummary, Description = JobPortalSwaggerOperationDocs.Talent.GetSentInvitationsDescription)]
        public async Task<IActionResult> GetSentInvitations([FromQuery] TalentSentInvitationQueryDTO query)
        {
            return ApiResultArgs(await service.GetSentInvitationsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a person in reach to apply for an Open job of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite To Apply (T3, D7-6, D7-7). Request Flow: TalentController.InviteToApply() -> TalentService.InviteToApplyAsync() -> usp_Invitation_Manage ActionId 1.
        /// Validation Details: InvitationDTOValidator; the body is at most 16 KB.
        /// </remarks>
        /// <param name="input">The person, the job and the note.</param>
        /// <returns>Sent, with the new id.</returns>
        /// <response code="201">Sent, with the new id.</response>
        /// <response code="400">An id or the note is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The person is not in reach, or the job is not an Open job of the unit.</response>
        /// <response code="409">The person cannot see the job, already applied, was already invited, or received too many invitations.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="422">The note breaks a rule, or the unit invited the person to 3 jobs in 30 days.</response>
        /// <response code="429">Too many invitations of the poster or the unit, or too many calls in a minute.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(TalentActionName.InviteToApply)]
        [EnableRateLimiting(PublicRateLimit.TalentPolicy)]
        [RequestSizeLimit(InvitationLimits.RequestMaxBytes)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.InviteToApplySummary, Description = JobPortalSwaggerOperationDocs.Talent.InviteToApplyDescription)]
        public async Task<IActionResult> InviteToApply([FromBody] InvitationDTO input)
        {
            return ApiResultArgs(await service.InviteToApplyAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a Pending invitation of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Withdraw on Sent Invitations (T4). Request Flow: TalentController.WithdrawInvitation() -> TalentService.WithdrawInvitationAsync() -> usp_Invitation_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The invitation id.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Withdrawn.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The invitation is not of the unit.</response>
        /// <response code="409">The invitation is no longer Pending, or the person applied.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(TalentActionName.WithdrawInvitation)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Talent.WithdrawInvitationSummary, Description = JobPortalSwaggerOperationDocs.Talent.WithdrawInvitationDescription)]
        public async Task<IActionResult> WithdrawInvitation([FromQuery] int id)
        {
            return ApiResultArgs(await service.WithdrawInvitationAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
