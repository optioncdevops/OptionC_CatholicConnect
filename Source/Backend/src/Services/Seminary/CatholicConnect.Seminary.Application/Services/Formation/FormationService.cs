namespace CatholicConnect.Seminary.Application.Services.Formation
{
    /// <summary>
    /// Business-logic implementation of IFormationService for the Seminary microservice (Formation).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, writes the tooltip and check texts from the catalog, maps the procedure outcomes to catalog messages with explicit status codes
    ///   (FormationStatusMap) and logs failures.
    /// </summary>
    public class FormationService(IFormationRepository repository, UserContextData userContext, ILogger<FormationService> logger): IFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminarians in formation the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation grid.
        /// Request Flow: FormationController.GetFormation() -> FormationService.GetGridAsync() -> IFormationRepository.GetGridAsync().
        /// Validation Details: FormationQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Who sees whom is decided in SQL Server; every row gets the text of its ProposeBlock (FormationStatusMap.ProposeReason) for the tooltip.
        /// Repository Interaction: Calls IFormationRepository.GetGridAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetGridAsync(FormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var page = await repository.GetGridAsync(query);
                foreach (var row in page.Items)
                {
                    row.ProposeReason = FormationStatusMap.ProposeReason(row.ProposeBlock);
                }

                result.ResultData = page;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(GetGridAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pending proposals of the seminarians the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Proposals card.
        /// Request Flow: FormationController.GetFormationProposals() -> FormationService.GetProposalsAsync() -> IFormationRepository.GetProposalsAsync().
        /// Validation Details: ProposalQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IFormationRepository.GetProposalsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetProposalsAsync(ProposalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetProposalsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(GetProposalsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Formation page and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the forms of the Formation page.
        /// Request Flow: FormationController.GetFormationLookups() -> FormationService.GetLookupsAsync() -> IFormationRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IFormationRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a FormationLookupsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetLookupsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetLookupsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the checks of a move of a seminarian to a stage.
        /// </summary>
        /// <remarks>
        /// Purpose: The checks shown in Propose Next Stage.
        /// Request Flow: FormationController.GetProposalChecks() -> FormationService.GetChecksAsync() -> IFormationRepository.GetChecksAsync().
        /// Validation Details: ProposalChecksQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A seminarian the caller does not see answers NotFound; every check gets its label (FormationStatusMap.CheckLabel).
        /// Repository Interaction: Calls IFormationRepository.GetChecksAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list of ProposalCheckResult; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The seminarian and the stage.</param>
        /// <returns>ResultArgs containing the checks.</returns>
        public async Task<ResultArgs> GetChecksAsync(ProposalChecksQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var checks = await repository.GetChecksAsync(query);
                if (checks.Result <= 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                foreach (var check in checks.Checks)
                {
                    check.Label = FormationStatusMap.CheckLabel(check.CheckType);
                }

                result.ResultData = checks.Checks;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(GetChecksAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a proposal of the next stage.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Next Stage (his Formator or an Admin; checked in SQL Server).
        /// Request Flow: FormationController.ProposeStage() -> FormationService.ProposeAsync() -> IFormationRepository.ProposeAsync().
        /// Validation Details: ProposeStageDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the proposal (the deciding Admins are notified); -6, -13, -16, -17, -18 and -19 are refusals.
        /// Repository Interaction: Calls IFormationRepository.ProposeAsync().
        /// Response Details: Created with "Proposal Sent For Approval."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ProposeAsync(ProposeStageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.ProposeAsync(input), ErrorCodes.Created, SeminaryMessages.ProposalSent);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(ProposeAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending proposal.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve (Formation Decisions group, checked by FeatureAccessFilter and again in SQL Server).
        /// Request Flow: FormationController.ApproveProposal() -> FormationService.ApproveAsync() -> IFormationRepository.ApproveAsync().
        /// Validation Details: ProposalDecisionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 moves the seminarian to the proposed stage; -6, -12, -13 and -15 are refusals.
        /// Repository Interaction: Calls IFormationRepository.ApproveAsync().
        /// Response Details: Success with "Approved. The Sponsor Can Now See The New Stage."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveAsync(ProposalDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.ApproveAsync(input), ErrorCodes.Success, SeminaryMessages.ProposalApproved);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(ApproveAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a pending proposal with a reason.
        /// </summary>
        /// <remarks>
        /// Purpose: Reject (Formation Decisions group).
        /// Request Flow: FormationController.RejectProposal() -> FormationService.RejectAsync() -> IFormationRepository.RejectAsync().
        /// Validation Details: RejectProposalDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the rejection (the proposer is notified); -6 and -15 are refusals.
        /// Repository Interaction: Calls IFormationRepository.RejectAsync().
        /// Response Details: Success with "Proposal Rejected."; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The proposal and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectAsync(RejectProposalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.RejectAsync(input), ErrorCodes.Success, SeminaryMessages.ProposalRejected);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(RejectAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Assigns a Formator to seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: Assign Formator (Formation Decisions group).
        /// Request Flow: FormationController.AssignFormator() -> FormationService.AssignFormatorAsync() -> IFormationRepository.AssignFormatorAsync().
        /// Validation Details: AssignFormatorDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the assignment (the Formator is notified); -6, -13, -15, -20 and -22 are refusals.
        /// Repository Interaction: Calls IFormationRepository.AssignFormatorAsync().
        /// Response Details: Success with "Formator Assigned."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminarians, the Formator and the first day.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AssignFormatorAsync(AssignFormatorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.AssignFormatorAsync(input), ErrorCodes.Success, SeminaryMessages.FormatorAssigned);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(AssignFormatorAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records a spiritual director (name and dates only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record Spiritual Director (Admin; checked in SQL Server).
        /// Request Flow: FormationController.SaveSpiritualDirector() -> FormationService.SaveSpiritualDirectorAsync() -> IFormationRepository.SaveSpiritualDirectorAsync().
        /// Validation Details: SpiritualDirectorDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the record; -6, -13, -21 and -22 are refusals.
        /// Repository Interaction: Calls IFormationRepository.SaveSpiritualDirectorAsync().
        /// Response Details: Success with "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminarian, the director and the dates.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSpiritualDirectorAsync(SpiritualDirectorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.SaveSpiritualDirectorAsync(input), ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(SaveSpiritualDirectorAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves year level changes, all or nothing.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Year Levels (Admin; checked in SQL Server).
        /// Request Flow: FormationController.SaveYearLevels() -> FormationService.SaveYearLevelsAsync() -> IFormationRepository.SaveYearLevelsAsync().
        /// Validation Details: YearLevelChangesDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; -6, -19 and -21 are refusals.
        /// Repository Interaction: Calls IFormationRepository.SaveYearLevelsAsync().
        /// Response Details: Success with "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The changes.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveYearLevelsAsync(YearLevelChangesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.SaveYearLevelsAsync(input), ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(SaveYearLevelsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records an out-of-order stage change with the sponsor's approval.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Stage Out Of Order (Formation Decisions group).
        /// Request Flow: FormationController.SkipStage() -> FormationService.SkipStageAsync() -> IFormationRepository.SkipStageAsync().
        /// Validation Details: SkipStageDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the change; -6, -13, -15, -17 and -19 are refusals.
        /// Repository Interaction: Calls IFormationRepository.SkipStageAsync().
        /// Response Details: Success with "Saved. The Sponsor Can Now See The New Stage."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The move, the reason and the sponsor's approval.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SkipStageAsync(SkipStageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.SkipStageAsync(input), ErrorCodes.Success, SeminaryMessages.StageChanged);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(SkipStageAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the sponsor's decision on the leave that waits for it.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Sponsor Decision on a leave (Formation Decisions group).
        /// Request Flow: FormationController.DecideLeave() -> FormationService.DecideLeaveAsync() -> IFormationRepository.DecideLeaveAsync().
        /// Validation Details: LeaveDecisionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the decision; -6, -13 and -15 are refusals.
        /// Repository Interaction: Calls IFormationRepository.DecideLeaveAsync().
        /// Response Details: Success with "Sponsor Decision Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminarian and the decision.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DecideLeaveAsync(LeaveDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = FormationStatusMap.Describe(await repository.DecideLeaveAsync(input), ErrorCodes.Success, SeminaryMessages.LeaveDecisionSaved);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.FormationFailed, nameof(DecideLeaveAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
