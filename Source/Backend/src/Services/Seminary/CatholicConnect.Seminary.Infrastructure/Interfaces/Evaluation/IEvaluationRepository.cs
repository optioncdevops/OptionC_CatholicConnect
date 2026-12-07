namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Evaluation
{
    /// <summary>
    /// Data access of Evaluations (module 6; Seminary.usp_Evaluation_Manage, script 632): the list, one evaluation, the lists, opening a cycle and the steps of an evaluation. The seminary and
    /// the caller always come from UserContextData; who sees what, the spiritual director's exclusion and who may act are checked in SQL Server.
    /// </summary>
    public interface IEvaluationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the evaluations the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Evaluations list.
        /// Request Flow: EvaluationService.GetListAsync() -> IEvaluationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: EvaluationQueryDTOValidator ran before the action.
        /// Business Logic: Admin every evaluation, Formator his seminarians' and every one in Faculty Review, Faculty those in Faculty Review; a row of his directee is marked Locked.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.One.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<EvaluationListResult>> GetListAsync(EvaluationQueryDTO query);

        /// <summary>
        /// Reads one evaluation with its form, votes, versions, history, courses and attached supervisor evaluations.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation page.
        /// Request Flow: EvaluationService.GetByIdAsync() -> IEvaluationRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result -6 when not found or not visible, -23 when the caller is his spiritual director (audited); the parts are read only when Result is 1.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Two.
        /// Response Details: The outcome and, when found, the evaluation and its parts.
        /// </remarks>
        /// <param name="id">The evaluation.</param>
        /// <returns>The outcome and the evaluation.</returns>
        Task<EvaluationDetailResult> GetByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the Evaluations pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters, Open Evaluation Cycle and the banner of seminarians without an evaluation.
        /// Request Flow: EvaluationService.GetLookupsAsync() -> IEvaluationRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The cycles, templates, rating scale, academic years, stages and year levels of the seminary; the seminarians only for an Admin with Formation Decisions.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Three.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<EvaluationLookupsResult> GetLookupsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Opens an evaluation cycle, or extends the open cycle of that name, with a draft per chosen Active seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Evaluation Cycle (Formation Decisions group).
        /// Request Flow: EvaluationService.OpenCycleAsync() -> IEvaluationRepository.OpenCycleAsync() -> SQL Server.
        /// Validation Details: OpenCycleDTOValidator ran before the action.
        /// Business Logic: The templates must be of the seminary and of the right kind; the seminarians and the Formators are notified.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Four.
        /// Response Details: The number of drafts created, or -6, -15, -24, -29, -31.
        /// </remarks>
        /// <param name="input">The cycle and who it covers.</param>
        /// <returns>The number of drafts created, or a negative result code.</returns>
        Task<int> OpenCycleAsync(OpenCycleDTO input);

        /// <summary>
        /// Starts a correction: a new Draft version of a released evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Correction (Formation Decisions group).
        /// Request Flow: EvaluationService.CreateCorrectionAsync() -> IEvaluationRepository.CreateCorrectionAsync() -> SQL Server.
        /// Validation Details: EvaluationRefDTOValidator ran before the action.
        /// Business Logic: Copies the narratives, answers and goals; the sponsor sees both versions.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Thirteen.
        /// Response Details: The new evaluation id, or -6, -15, -23, -24.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>The new evaluation id, or a negative result code.</returns>
        Task<int> CreateCorrectionAsync(EvaluationRefDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Formator's draft, or saves and submits it for faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Draft and Submit.
        /// Request Flow: EvaluationService.SaveDraftAsync() / SubmitAsync() -> IEvaluationRepository.SaveDraftAsync() -> SQL Server.
        /// Validation Details: EvaluationDraftDTOValidator ran before the action.
        /// Business Logic: His Formator, the draft's author or an Admin with Formation Decisions; Draft or Sent Back; a submit needs the self-evaluation submitted or waived.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Five (save) or DefaultNumber.Six (submit).
        /// Response Details: 1, or -6, -23, -24, -25, -28.
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <param name="submit">True to submit after saving.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SaveDraftAsync(EvaluationDraftDTO input, bool submit);

        /// <summary>
        /// Waives the self-evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Waive Self-Evaluation (Formation Decisions group).
        /// Request Flow: EvaluationService.WaiveSelfEvaluationAsync() -> IEvaluationRepository.WaiveSelfEvaluationAsync() -> SQL Server.
        /// Validation Details: WaiveSelfEvaluationDTOValidator ran before the action.
        /// Business Logic: Only while Draft or Sent Back and the self-evaluation is pending.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Seven.
        /// Response Details: 1, or -6, -15, -23, -24.
        /// </remarks>
        /// <param name="input">The evaluation and the reason.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> WaiveSelfEvaluationAsync(WaiveSelfEvaluationDTO input);

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty).
        /// Request Flow: EvaluationService.VoteAsync() -> IEvaluationRepository.VoteAsync() -> SQL Server.
        /// Validation Details: VoteDTOValidator ran before the action.
        /// Business Logic: Only during an open faculty review; one vote per staff member.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1, or -6, -23, -24, -30.
        /// </remarks>
        /// <param name="input">The evaluation, the vote and the comment.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> VoteAsync(VoteDTO input);

        /// <summary>
        /// Closes the faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Close Review (Formation Decisions group).
        /// Request Flow: EvaluationService.CloseReviewAsync() -> IEvaluationRepository.CloseReviewAsync() -> SQL Server.
        /// Validation Details: EvaluationRefDTOValidator ran before the action.
        /// Business Logic: Only during an open faculty review.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Nine.
        /// Response Details: 1, or -6, -15, -23, -24.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> CloseReviewAsync(EvaluationRefDTO input);

        /// <summary>
        /// Sends the evaluation back to the Formator with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Back (Formation Decisions group).
        /// Request Flow: EvaluationService.SendBackAsync() -> IEvaluationRepository.SendBackAsync() -> SQL Server.
        /// Validation Details: SendBackDTOValidator ran before the action.
        /// Business Logic: Only once the review is closed; the review opens again on the next submit; the author is notified.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Ten.
        /// Response Details: 1, or -6, -15, -23, -24.
        /// </remarks>
        /// <param name="input">The evaluation and the note.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SendBackAsync(SendBackDTO input);

        /// <summary>
        /// Records the Admin's recommendation and signature.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign (Formation Decisions group).
        /// Request Flow: EvaluationService.SignAsync() -> IEvaluationRepository.SignAsync() -> SQL Server.
        /// Validation Details: SignEvaluationDTOValidator ran before the action.
        /// Business Logic: Only once the review is closed and never by the draft's author; the seminarian is notified.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1, or -6, -15, -23, -24, -26.
        /// </remarks>
        /// <param name="input">The evaluation, the recommendation and the conditions.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SignAsync(SignEvaluationDTO input);

        /// <summary>
        /// Releases the evaluation to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release (Formation Decisions group).
        /// Request Flow: EvaluationService.ReleaseAsync() -> IEvaluationRepository.ReleaseAsync() -> SQL Server.
        /// Validation Details: EvaluationRefDTOValidator ran before the action.
        /// Business Logic: Only after the seminarian's reading or refusal, with the Admin signature and a signed consent form; the evaluation is locked.
        /// Repository Interaction: StoredProcedure.EvaluationManage, ActionId DefaultNumber.Twelve.
        /// Response Details: 1, or -6, -15, -23, -24, -27.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> ReleaseAsync(EvaluationRefDTO input);

        #endregion PUT Methods
    }
}
