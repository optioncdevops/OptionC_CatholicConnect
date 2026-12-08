namespace CatholicConnect.JobPortal.Application.Services.Invitation
{
    /// <summary>
    /// The seeker's side of the invitations to apply (phase JP7, PHASE.md T5, D7-10 to D7-12).
    /// Service Responsibility:
    /// - Owns the ResultArgs of My Invitations, Not Interested (with the optional block of the employer), Blocked Employers and Unblock; maps every TalentStatus
    ///   code of the procedure to a catalog message. The procedure reads the person from the token's account, so another person's invitation answers 404.
    /// - The logs carry ids only.
    /// </summary>
    public class InvitationService(IInvitationRepository repository, UserContextData userContext, ILogger<InvitationService> logger): IInvitationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the invitations the person received; the procedure marks the invitation notices read.
        /// </summary>
        /// <remarks>
        /// Purpose: My Invitations (T5, D7-12).
        /// Request Flow: InvitationController.GetMyInvitations() -> InvitationService.GetMyInvitationsAsync() -> IInvitationRepository.GetMyInvitationsAsync().
        /// Validation Details: MyInvitationQueryDTOValidator ran before the action (page size at most 50).
        /// Business Logic: Newest first; Pending only by default; a withdrawn invitation is never listed; View Job only when the person may see the job now;
        /// answering only while Pending, not applied and the job Open.
        /// Response Details: Success with "Data retrieved successfully." and the page; Forbidden when the account is no longer a current Job Seeker;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Pending only or all, and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MyInvitationResult, or the refusal.</returns>
        public async Task<ResultArgs> GetMyInvitationsAsync(MyInvitationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetMyInvitationsAsync(query);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    TalentStatus.NotFound or TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited
                        or TalentStatus.NotChangeable or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)TalentStatus.Done ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.InvitationFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the employers the person blocked.
        /// </summary>
        /// <remarks>
        /// Purpose: Blocked Employers (T5, D7-11).
        /// Request Flow: InvitationController.GetBlockedEmployers() -> InvitationService.GetBlockedEmployersAsync() -> IInvitationRepository.GetBlockedEmployersAsync().
        /// Validation Details: BlockedEmployerQueryDTOValidator ran before the action (page size at most 50).
        /// Business Logic: Newest first; the names are those of the time of the block.
        /// Response Details: Success with "Data retrieved successfully." and the page; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a PagedResult of BlockedEmployerResult, or the refusal.</returns>
        public async Task<ResultArgs> GetBlockedEmployersAsync(BlockedEmployerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetBlockedEmployersAsync(query);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)read.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    TalentStatus.NotFound or TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited
                        or TalentStatus.NotChangeable or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = read.Result == (int)TalentStatus.Done ? read.Data : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.InvitationFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers an invitation Not Interested, optionally blocking the employer.
        /// </summary>
        /// <remarks>
        /// Purpose: Not Interested on My Invitations (T5, D7-11, D7-13).
        /// Request Flow: InvitationController.DeclineInvitation() -> InvitationService.DeclineInvitationAsync() -> IInvitationRepository.DeclineInvitationAsync().
        /// Validation Details: InvitationDeclineDTOValidator ran before the action (invitation id above 0); the body is at most 16 KB.
        /// Business Logic: Only the person's own Pending invitation they did not apply to; the notice of it is marked read; with the block the unit can no longer
        /// find, open or invite the person (it looks to the unit as if the person were out of reach). The employer is not told.
        /// Response Details: Success with "Invitation declined." or "Invitation declined. This employer cannot invite you again."; NotFound "Invitation not
        /// found."; Conflict "This invitation can no longer be changed."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The invitation and the block choice.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeclineInvitationAsync(InvitationDeclineDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.DeclineInvitationAsync(input);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)saved.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, input.BlockEmployer ? JobPortalMessages.InvitationDeclinedBlocked : JobPortalMessages.InvitationDeclined),
                    TalentStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.InvitationNotFound),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    TalentStatus.NotChangeable => (ErrorCodes.Conflict, JobPortalMessages.InvitationNotChangeable),
                    TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited or TalentStatus.TooManyInvitations
                        or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.InvitationFailed, userContext.UserId, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the person's block of an employer.
        /// </summary>
        /// <remarks>
        /// Purpose: Unblock on Blocked Employers (T5, D7-11).
        /// Request Flow: InvitationController.UnblockEmployer() -> InvitationService.UnblockEmployerAsync() -> IInvitationRepository.UnblockEmployerAsync().
        /// Validation Details: EmployerBlockDTOValidator ran before the action (employer kind 1 to 3, id above 0); the body is at most 16 KB.
        /// Business Logic: The unit can find, open and invite the person again (while the person stays Open to Work and in reach).
        /// Response Details: Success with "This employer can invite you again."; NotFound "Employer not found." (no such block); Forbidden; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="input">The employer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UnblockEmployerAsync(EmployerBlockDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UnblockEmployerAsync(input);
                (result.StatusCode, result.StatusMessage) = (TalentStatus)saved.Result switch
                {
                    TalentStatus.Done => (ErrorCodes.Success, JobPortalMessages.EmployerUnblocked),
                    TalentStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.EmployerNotFound),
                    TalentStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    TalentStatus.Invalid or TalentStatus.JobNotFound or TalentStatus.CannotSeeJob or TalentStatus.AlreadyApplied or TalentStatus.AlreadyInvited or TalentStatus.NotChangeable
                        or TalentStatus.TooManyInvitations or TalentStatus.TooManyProfiles or TalentStatus.PersonUnitLimit or TalentStatus.PersonLimit or TalentStatus.PageTooFar or TalentStatus.TooManyUnitProfiles or TalentStatus.GroupLimitedJob => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.InvitationFailed, userContext.UserId, input.EmployerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
