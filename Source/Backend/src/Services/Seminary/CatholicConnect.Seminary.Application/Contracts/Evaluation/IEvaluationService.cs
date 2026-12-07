namespace CatholicConnect.Seminary.Application.Contracts.Evaluation
{
    /// <summary>
    /// Service contract of Evaluations (module 6; URD 6, 7.6, 8.4, 9.2): the list, one evaluation, the lists, opening a cycle and every step of an evaluation from the draft to the release and
    /// a correction. Every method answers ResultArgs with the API's message.
    /// </summary>
    public interface IEvaluationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the evaluations the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Evaluations list.
        /// Request Flow: EvaluationController.GetEvaluations() -> IEvaluationService.GetListAsync() -> IEvaluationRepository.GetListAsync().
        /// Validation Details: EvaluationQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only; who sees what is decided in SQL Server.
        /// Service Interaction: Calls IEvaluationRepository.GetListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(EvaluationQueryDTO query);

        /// <summary>
        /// Returns one evaluation with its parts and the caller's permissions.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation page.
        /// Request Flow: EvaluationController.GetEvaluation() -> IEvaluationService.GetByIdAsync() -> IEvaluationRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; -23 answers Forbidden (the spiritual director's attempt was audited in SQL Server).
        /// Service Interaction: Calls IEvaluationRepository.GetByIdAsync().
        /// Response Details: Success with an EvaluationDetailResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The evaluation.</param>
        /// <returns>ResultArgs containing the evaluation.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Evaluations pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters, Open Evaluation Cycle and the banner.
        /// Request Flow: EvaluationController.GetEvaluationLookups() -> IEvaluationService.GetLookupsAsync() -> IEvaluationRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IEvaluationRepository.GetLookupsAsync().
        /// Response Details: Success with an EvaluationLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Opens an evaluation cycle with a draft per chosen Active seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Evaluation Cycle (Formation Decisions group).
        /// Request Flow: EvaluationController.OpenEvaluationCycle() -> IEvaluationService.OpenCycleAsync() -> IEvaluationRepository.OpenCycleAsync().
        /// Validation Details: OpenCycleDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the number of drafts created (returned as the data); the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.OpenCycleAsync().
        /// Response Details: Created "Cycle Opened Successfully." with the number of drafts; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The cycle and who it covers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> OpenCycleAsync(OpenCycleDTO input);

        /// <summary>
        /// Starts a correction of a released evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Correction (Formation Decisions group).
        /// Request Flow: EvaluationController.CreateEvaluationCorrection() -> IEvaluationService.CreateCorrectionAsync() -> IEvaluationRepository.CreateCorrectionAsync().
        /// Validation Details: EvaluationRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new evaluation id (returned as the data); the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.CreateCorrectionAsync().
        /// Response Details: Created "Correction Created. The Sponsor Sees Both Versions." with the new id; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateCorrectionAsync(EvaluationRefDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Formator's draft.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Draft.
        /// Request Flow: EvaluationController.SaveEvaluationDraft() -> IEvaluationService.SaveDraftAsync() -> IEvaluationRepository.SaveDraftAsync().
        /// Validation Details: EvaluationDraftDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.SaveDraftAsync() without submitting.
        /// Response Details: Success "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveDraftAsync(EvaluationDraftDTO input);

        /// <summary>
        /// Saves and submits the Formator's draft for faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit.
        /// Request Flow: EvaluationController.SubmitEvaluation() -> IEvaluationService.SubmitAsync() -> IEvaluationRepository.SaveDraftAsync().
        /// Validation Details: EvaluationDraftDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the submit; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.SaveDraftAsync() with submit.
        /// Response Details: Success "Submitted For Faculty Review."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SubmitAsync(EvaluationDraftDTO input);

        /// <summary>
        /// Waives the self-evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Waive Self-Evaluation (Formation Decisions group).
        /// Request Flow: EvaluationController.WaiveSelfEvaluation() -> IEvaluationService.WaiveSelfEvaluationAsync() -> IEvaluationRepository.WaiveSelfEvaluationAsync().
        /// Validation Details: WaiveSelfEvaluationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the waiver; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.WaiveSelfEvaluationAsync().
        /// Response Details: Success "Self-Evaluation Waived."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> WaiveSelfEvaluationAsync(WaiveSelfEvaluationDTO input);

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty).
        /// Request Flow: EvaluationController.VoteOnEvaluation() -> IEvaluationService.VoteAsync() -> IEvaluationRepository.VoteAsync().
        /// Validation Details: VoteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the vote; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.VoteAsync().
        /// Response Details: Success "Vote Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation, the vote and the comment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> VoteAsync(VoteDTO input);

        /// <summary>
        /// Closes the faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Close Review (Formation Decisions group).
        /// Request Flow: EvaluationController.CloseEvaluationReview() -> IEvaluationService.CloseReviewAsync() -> IEvaluationRepository.CloseReviewAsync().
        /// Validation Details: EvaluationRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 closes the review; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.CloseReviewAsync().
        /// Response Details: Success "Review Closed."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CloseReviewAsync(EvaluationRefDTO input);

        /// <summary>
        /// Sends the evaluation back to the Formator.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Back (Formation Decisions group).
        /// Request Flow: EvaluationController.SendEvaluationBack() -> IEvaluationService.SendBackAsync() -> IEvaluationRepository.SendBackAsync().
        /// Validation Details: SendBackDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 sends it back; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.SendBackAsync().
        /// Response Details: Success "Sent Back To The Formator."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SendBackAsync(SendBackDTO input);

        /// <summary>
        /// Records the Admin's recommendation and signature.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign (Formation Decisions group).
        /// Request Flow: EvaluationController.SignEvaluation() -> IEvaluationService.SignAsync() -> IEvaluationRepository.SignAsync().
        /// Validation Details: SignEvaluationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the signature; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.SignAsync().
        /// Response Details: Success "Signed Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation, the recommendation and the conditions.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SignAsync(SignEvaluationDTO input);

        /// <summary>
        /// Releases the evaluation to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release (Formation Decisions group).
        /// Request Flow: EvaluationController.ReleaseEvaluation() -> IEvaluationService.ReleaseAsync() -> IEvaluationRepository.ReleaseAsync().
        /// Validation Details: EvaluationRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the release; the negative outcomes map through EvaluationStatusMap.
        /// Service Interaction: Calls IEvaluationRepository.ReleaseAsync().
        /// Response Details: Success "Released To The Sponsor."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReleaseAsync(EvaluationRefDTO input);

        #endregion PUT Methods
    }
}
