namespace CatholicConnect.JobPortal.API.Controllers.Invitation
{
    /// <summary>
    /// The seeker's side of the invitations to apply (phase JP7, PHASE.md T5, D7-10 to D7-12). Every action needs a Job Portal token of a current Job Seeker
    /// (SeekerAccessFilter); the procedure reads the person from the token's account, so another person's invitation answers 404.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Invitation.ControllerDescription)]
    public class InvitationController(IInvitationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the invitations the seeker received and marks the invitation notices read.
        /// </summary>
        /// <remarks>
        /// Purpose: My Invitations (T5, D7-12). Request Flow: InvitationController.GetMyInvitations() -> InvitationService.GetMyInvitationsAsync() -> usp_Invitation_Manage ActionId 6.
        /// Validation Details: MyInvitationQueryDTOValidator.
        /// </remarks>
        /// <param name="query">Pending only or all, and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.GetMyInvitations)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Invitation.GetMyInvitationsSummary, Description = JobPortalSwaggerOperationDocs.Invitation.GetMyInvitationsDescription)]
        public async Task<IActionResult> GetMyInvitations([FromQuery] MyInvitationQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyInvitationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the employers the seeker blocked.
        /// </summary>
        /// <remarks>
        /// Purpose: Blocked Employers (T5, D7-11). Request Flow: InvitationController.GetBlockedEmployers() -> InvitationService.GetBlockedEmployersAsync() -> usp_Invitation_Manage ActionId 7.
        /// Validation Details: BlockedEmployerQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(TalentActionName.GetBlockedEmployers)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Invitation.GetBlockedEmployersSummary, Description = JobPortalSwaggerOperationDocs.Invitation.GetBlockedEmployersDescription)]
        public async Task<IActionResult> GetBlockedEmployers([FromQuery] BlockedEmployerQueryDTO query)
        {
            return ApiResultArgs(await service.GetBlockedEmployersAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers an invitation Not Interested, optionally blocking the employer.
        /// </summary>
        /// <remarks>
        /// Purpose: Not Interested (T5, D7-11). Request Flow: InvitationController.DeclineInvitation() -> InvitationService.DeclineInvitationAsync() -> usp_Invitation_Manage ActionId 2.
        /// Validation Details: InvitationDeclineDTOValidator; the body is at most 16 KB.
        /// </remarks>
        /// <param name="input">The invitation and the block choice.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Declined.</response>
        /// <response code="400">The invitation id is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The invitation is not the seeker's.</response>
        /// <response code="409">The invitation is no longer Pending, or the seeker applied.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(TalentActionName.DeclineInvitation)]
        [RequestSizeLimit(InvitationLimits.RequestMaxBytes)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Invitation.DeclineInvitationSummary, Description = JobPortalSwaggerOperationDocs.Invitation.DeclineInvitationDescription)]
        public async Task<IActionResult> DeclineInvitation([FromBody] InvitationDeclineDTO input)
        {
            return ApiResultArgs(await service.DeclineInvitationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Removes the seeker's block of an employer.
        /// </summary>
        /// <remarks>
        /// Purpose: Unblock (T5, D7-11). Request Flow: InvitationController.UnblockEmployer() -> InvitationService.UnblockEmployerAsync() -> usp_Invitation_Manage ActionId 8.
        /// Validation Details: EmployerBlockDTOValidator; the body is at most 16 KB.
        /// </remarks>
        /// <param name="input">The employer.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Unblocked.</response>
        /// <response code="400">The employer is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">The seeker has no block of the employer.</response>
        /// <response code="413">The body is larger than 16 KB.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(TalentActionName.UnblockEmployer)]
        [RequestSizeLimit(InvitationLimits.RequestMaxBytes)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Invitation.UnblockEmployerSummary, Description = JobPortalSwaggerOperationDocs.Invitation.UnblockEmployerDescription)]
        public async Task<IActionResult> UnblockEmployer([FromBody] EmployerBlockDTO input)
        {
            return ApiResultArgs(await service.UnblockEmployerAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
