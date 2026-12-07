namespace CatholicConnect.Seminary.Application.Services.Evaluation
{
    /// <summary>
    /// Business-logic implementation of IEvaluationService for the Seminary microservice (Evaluations).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes to catalog messages with explicit status codes (EvaluationStatusMap) and logs failures.
    /// </summary>
    public class EvaluationService(IEvaluationRepository repository, UserContextData userContext, ILogger<EvaluationService> logger): IEvaluationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the evaluations the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Evaluations list.
        /// Request Flow: EvaluationController.GetEvaluations() -> EvaluationService.GetListAsync() -> IEvaluationRepository.GetListAsync().
        /// Validation Details: EvaluationQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given; who sees what is decided in SQL Server.
        /// Repository Interaction: Calls IEvaluationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(EvaluationQueryDTO query)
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
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(GetListAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one evaluation with its parts and the caller's permissions.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation page.
        /// Request Flow: EvaluationController.GetEvaluation() -> EvaluationService.GetByIdAsync() -> IEvaluationRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Result 1 answers the evaluation; -6 NotFound; -23 Forbidden "Excluded: You Are Recorded As His Spiritual Director." (audited in SQL Server).
        /// Repository Interaction: Calls IEvaluationRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an EvaluationDetailResult; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The evaluation.</param>
        /// <returns>ResultArgs containing the evaluation.</returns>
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
                if (detail.Result == EvaluationLimits.ResultFound && detail.Evaluation is not null)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(detail.Result == EvaluationLimits.ResultFound ? AdmissionLimits.ResultNotFound : detail.Result, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(GetByIdAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Evaluations pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters, Open Evaluation Cycle and the banner.
        /// Request Flow: EvaluationController.GetEvaluationLookups() -> EvaluationService.GetLookupsAsync() -> IEvaluationRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IEvaluationRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an EvaluationLookupsResult; UnAuthorized; InternalServerError (logged).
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
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Opens an evaluation cycle with a draft per chosen Active seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Evaluation Cycle (Formation Decisions group, checked by FeatureAccessFilter and again in SQL Server).
        /// Request Flow: EvaluationController.OpenEvaluationCycle() -> EvaluationService.OpenCycleAsync() -> IEvaluationRepository.OpenCycleAsync().
        /// Validation Details: OpenCycleDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the number of drafts created and is returned as the data; -6, -15, -24, -29 and -31 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.OpenCycleAsync().
        /// Response Details: Created with "Cycle Opened Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The cycle and who it covers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> OpenCycleAsync(OpenCycleDTO input)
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

                int outcome = await repository.OpenCycleAsync(input);
                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(outcome, ErrorCodes.Created, SeminaryMessages.CycleOpened);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(OpenCycleAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts a correction of a released evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Correction (Formation Decisions group).
        /// Request Flow: EvaluationController.CreateEvaluationCorrection() -> EvaluationService.CreateCorrectionAsync() -> IEvaluationRepository.CreateCorrectionAsync().
        /// Validation Details: EvaluationRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new evaluation id and is returned as the data; -6, -15, -23 and -24 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.CreateCorrectionAsync().
        /// Response Details: Created with "Correction Created. The Sponsor Sees Both Versions."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateCorrectionAsync(EvaluationRefDTO input)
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

                int outcome = await repository.CreateCorrectionAsync(input);
                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(outcome, ErrorCodes.Created, SeminaryMessages.CorrectionCreated);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(CreateCorrectionAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Formator's draft.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Draft.
        /// Request Flow: EvaluationController.SaveEvaluationDraft() -> EvaluationService.SaveDraftAsync() -> IEvaluationRepository.SaveDraftAsync().
        /// Validation Details: EvaluationDraftDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; -6, -23, -24 and -28 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.SaveDraftAsync() without submitting.
        /// Response Details: Success with "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveDraftAsync(EvaluationDraftDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.SaveDraftAsync(input, false), ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(SaveDraftAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves and submits the Formator's draft for faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit.
        /// Request Flow: EvaluationController.SubmitEvaluation() -> EvaluationService.SubmitAsync() -> IEvaluationRepository.SaveDraftAsync().
        /// Validation Details: EvaluationDraftDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the submit (the voters are notified); -6, -23, -24, -25 and -28 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.SaveDraftAsync() with submit.
        /// Response Details: Success with "Submitted For Faculty Review."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SubmitAsync(EvaluationDraftDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.SaveDraftAsync(input, true), ErrorCodes.Success, SeminaryMessages.EvaluationSubmitted);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(SubmitAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Waives the self-evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Waive Self-Evaluation (Formation Decisions group).
        /// Request Flow: EvaluationController.WaiveSelfEvaluation() -> EvaluationService.WaiveSelfEvaluationAsync() -> IEvaluationRepository.WaiveSelfEvaluationAsync().
        /// Validation Details: WaiveSelfEvaluationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the waiver; -6, -15, -23 and -24 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.WaiveSelfEvaluationAsync().
        /// Response Details: Success with "Self-Evaluation Waived."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> WaiveSelfEvaluationAsync(WaiveSelfEvaluationDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.WaiveSelfEvaluationAsync(input), ErrorCodes.Success, SeminaryMessages.SelfEvaluationWaived);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(WaiveSelfEvaluationAsync), userContext.UserId, userContext.SeminaryId);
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
        /// Request Flow: EvaluationController.VoteOnEvaluation() -> EvaluationService.VoteAsync() -> IEvaluationRepository.VoteAsync().
        /// Validation Details: VoteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the vote; -6, -23, -24 and -30 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.VoteAsync().
        /// Response Details: Success with "Vote Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation, the vote and the comment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> VoteAsync(VoteDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.VoteAsync(input), ErrorCodes.Success, SeminaryMessages.VoteRecorded);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(VoteAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Closes the faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Close Review (Formation Decisions group).
        /// Request Flow: EvaluationController.CloseEvaluationReview() -> EvaluationService.CloseReviewAsync() -> IEvaluationRepository.CloseReviewAsync().
        /// Validation Details: EvaluationRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 closes the review; -6, -15, -23 and -24 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.CloseReviewAsync().
        /// Response Details: Success with "Review Closed."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CloseReviewAsync(EvaluationRefDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.CloseReviewAsync(input), ErrorCodes.Success, SeminaryMessages.ReviewClosed);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(CloseReviewAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends the evaluation back to the Formator.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Back (Formation Decisions group).
        /// Request Flow: EvaluationController.SendEvaluationBack() -> EvaluationService.SendBackAsync() -> IEvaluationRepository.SendBackAsync().
        /// Validation Details: SendBackDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 sends it back (the author is notified); -6, -15, -23 and -24 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.SendBackAsync().
        /// Response Details: Success with "Sent Back To The Formator."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SendBackAsync(SendBackDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.SendBackAsync(input), ErrorCodes.Success, SeminaryMessages.EvaluationSentBack);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(SendBackAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the Admin's recommendation and signature.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign (Formation Decisions group).
        /// Request Flow: EvaluationController.SignEvaluation() -> EvaluationService.SignAsync() -> IEvaluationRepository.SignAsync().
        /// Validation Details: SignEvaluationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the signature (the seminarian is notified); -6, -15, -23, -24 and -26 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.SignAsync().
        /// Response Details: Success with "Signed Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation, the recommendation and the conditions.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SignAsync(SignEvaluationDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.SignAsync(input), ErrorCodes.Success, SeminaryMessages.EvaluationSigned);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(SignAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Releases the evaluation to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release (Formation Decisions group).
        /// Request Flow: EvaluationController.ReleaseEvaluation() -> EvaluationService.ReleaseAsync() -> IEvaluationRepository.ReleaseAsync().
        /// Validation Details: EvaluationRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the release (the evaluation is locked; the seminarian is notified); -6, -15, -23, -24 and -27 are refusals.
        /// Repository Interaction: Calls IEvaluationRepository.ReleaseAsync().
        /// Response Details: Success with "Released To The Sponsor."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReleaseAsync(EvaluationRefDTO input)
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

                (result.StatusCode, result.StatusMessage) = EvaluationStatusMap.Describe(await repository.ReleaseAsync(input), ErrorCodes.Success, SeminaryMessages.EvaluationReleased);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.EvaluationsFailed, nameof(ReleaseAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
