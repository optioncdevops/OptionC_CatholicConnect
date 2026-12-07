namespace CatholicConnect.Seminary.Application.Services.Milestone
{
    /// <summary>
    /// Business-logic implementation of IMilestoneService for the Seminary microservice (Milestones).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, writes the label and canon of every check from the catalog, maps the procedure outcomes to catalog messages with explicit status codes
    ///   (MilestoneStatusMap) and logs failures.
    /// </summary>
    public class MilestoneService(IMilestoneRepository repository, UserContextData userContext, ILogger<MilestoneService> logger): IMilestoneService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Milestones pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and Add Petition.
        /// Request Flow: MilestoneController.GetMilestoneLookups() -> MilestoneService.GetLookupsAsync() -> IMilestoneRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IMilestoneRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a MilestoneLookupsResult; UnAuthorized; InternalServerError (logged).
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
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the petitions the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Milestones list.
        /// Request Flow: MilestoneController.GetPetitions() -> MilestoneService.GetListAsync() -> IMilestoneRepository.GetListAsync().
        /// Validation Details: PetitionQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given; who sees which petition is decided in SQL Server.
        /// Repository Interaction: Calls IMilestoneRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(PetitionQueryDTO query)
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

                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(GetListAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one petition with its labelled canonical checks, votes and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The petition page.
        /// Request Flow: MilestoneController.GetPetition() -> MilestoneService.GetByIdAsync() -> IMilestoneRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Result 1 with a petition answers it, every check labelled through MilestoneStatusMap.Check; anything else NotFound.
        /// Repository Interaction: Calls IMilestoneRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PetitionDetailResult; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The petition.</param>
        /// <returns>ResultArgs containing the petition.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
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

                var detail = await repository.GetByIdAsync(id);
                if (detail.Result == MilestoneLimits.ResultFound && detail.Petition is not null)
                {
                    foreach (var check in detail.Checks)
                    {
                        (check.Label, check.Canon) = MilestoneStatusMap.Check(check.CheckType);
                    }

                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
                else
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(GetByIdAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Enters a paper petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Petition (Formation Decisions group, checked by FeatureAccessFilter and again in SQL Server).
        /// Request Flow: MilestoneController.AddPetition() -> MilestoneService.AddAsync() -> IMilestoneRepository.AddAsync().
        /// Validation Details: AddPetitionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -1, -6 and -15 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAsync(AddPetitionDTO input)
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

                int outcome = await repository.AddAsync(input);
                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(outcome, ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(AddAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the facts the canonical checks need.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Petition Details (Formation Decisions group).
        /// Request Flow: MilestoneController.SavePetitionDetails() -> MilestoneService.SaveFactsAsync() -> IMilestoneRepository.SaveFactsAsync().
        /// Validation Details: PetitionFactsDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; -6, -15 and -24 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.SaveFactsAsync().
        /// Response Details: Success with "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition and its facts.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveFactsAsync(PetitionFactsDTO input)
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

                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(await repository.SaveFactsAsync(input), ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(SaveFactsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Opens the vote on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Voting (Formation Decisions group).
        /// Request Flow: MilestoneController.OpenPetitionVoting() -> MilestoneService.OpenVotingAsync() -> IMilestoneRepository.OpenVotingAsync().
        /// Validation Details: PetitionRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 opens the vote (the voters are notified); -6, -15 and -24 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.OpenVotingAsync().
        /// Response Details: Success with "Voting Opened."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> OpenVotingAsync(PetitionRefDTO input)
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

                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(await repository.OpenVotingAsync(input), ErrorCodes.Success, SeminaryMessages.VotingOpened);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(OpenVotingAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty; checked in SQL Server).
        /// Request Flow: MilestoneController.VoteOnPetition() -> MilestoneService.VoteAsync() -> IMilestoneRepository.VoteAsync().
        /// Validation Details: PetitionVoteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the vote; -6, -23, -24 and -30 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.VoteAsync().
        /// Response Details: Success with "Vote Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition, the vote and the comment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> VoteAsync(PetitionVoteDTO input)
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

                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(await repository.VoteAsync(input), ErrorCodes.Success, SeminaryMessages.VoteRecorded);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(VoteAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the recommendation and sends the petition to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Send To Sponsor (Formation Decisions group).
        /// Request Flow: MilestoneController.SendPetitionToSponsor() -> MilestoneService.SendToSponsorAsync() -> IMilestoneRepository.SendToSponsorAsync().
        /// Validation Details: SendToSponsorDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the sending; -6, -15, -24 and -42 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.SendToSponsorAsync().
        /// Response Details: Success with "Sent To The Sponsor."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition, the recommendation and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SendToSponsorAsync(SendToSponsorDTO input)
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

                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(await repository.SendToSponsorAsync(input), ErrorCodes.Success, SeminaryMessages.PetitionSent);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(SendToSponsorAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the sponsor's decision.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Decision (Formation Decisions group).
        /// Request Flow: MilestoneController.RecordPetitionDecision() -> MilestoneService.RecordDecisionAsync() -> IMilestoneRepository.RecordDecisionAsync().
        /// Validation Details: PetitionDecisionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the decision (the seminarian is notified); -6, -15 and -24 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.RecordDecisionAsync().
        /// Response Details: Success with "Decision Recorded Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition and the decision.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordDecisionAsync(PetitionDecisionDTO input)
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

                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(await repository.RecordDecisionAsync(input), ErrorCodes.Success, SeminaryMessages.DecisionRecorded);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(RecordDecisionAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the ceremony: the milestone is received.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Ceremony (Formation Decisions group).
        /// Request Flow: MilestoneController.RecordCeremony() -> MilestoneService.RecordCeremonyAsync() -> IMilestoneRepository.RecordCeremonyAsync().
        /// Validation Details: CeremonyDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the ceremony; -6, -15, -24, -43 and -44 are refusals.
        /// Repository Interaction: Calls IMilestoneRepository.RecordCeremonyAsync().
        /// Response Details: Success with "Ceremony Recorded Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The petition and the ceremony.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordCeremonyAsync(CeremonyDTO input)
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

                (result.StatusCode, result.StatusMessage) = MilestoneStatusMap.Describe(await repository.RecordCeremonyAsync(input), ErrorCodes.Success, SeminaryMessages.CeremonyRecorded);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.MilestonesFailed, nameof(RecordCeremonyAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
