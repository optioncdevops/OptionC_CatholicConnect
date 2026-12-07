namespace CatholicConnect.Seminary.API.Controllers.Evaluation
{
    /// <summary>
    /// API controller of Evaluations (feature 5; URD 6, 7.6, 8.4, 9.2): the list, one evaluation, the lists of the pages, opening a cycle and every step of an evaluation. Every action needs a
    /// Seminary Portal token with an entered seminary and the right on the feature; opening a cycle, waiving, closing the review, sending back, signing, releasing and correcting also need the
    /// Formation Decisions group. Who may write the draft or vote, and the spiritual director's exclusion, are checked in the database.
    /// Service Responsibility:
    /// - IEvaluationService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Evaluations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Evaluation.ControllerDescription)]
    public class EvaluationController(IEvaluationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the evaluations the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Evaluations list (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> EvaluationController.GetEvaluations() -> IEvaluationService.GetListAsync() -> Database.
        /// Validation Details: EvaluationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Evaluations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of EvaluationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetEvaluations)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.GetEvaluationsSummary, Description = SeminarySwaggerOperationDocs.Evaluation.GetEvaluationsDescription)]
        public async Task<IActionResult> GetEvaluations([FromQuery] EvaluationQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation page.
        /// Request Flow: Client API GET -> EvaluationController.GetEvaluation() -> IEvaluationService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Evaluations; who sees what and the spiritual director's exclusion are checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding an EvaluationDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The evaluation.</param>
        /// <returns>The evaluation.</returns>
        /// <response code="200">The evaluation.</response>
        /// <response code="403">No right on the feature, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.GetEvaluationSummary, Description = SeminarySwaggerOperationDocs.Evaluation.GetEvaluationDescription)]
        public async Task<IActionResult> GetEvaluation(int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Evaluations pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters, Open Evaluation Cycle and the banner.
        /// Request Flow: Client API GET -> EvaluationController.GetEvaluationLookups() -> IEvaluationService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Evaluations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding an EvaluationLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetEvaluationLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.GetEvaluationLookupsSummary, Description = SeminarySwaggerOperationDocs.Evaluation.GetEvaluationLookupsDescription)]
        public async Task<IActionResult> GetEvaluationLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Opens an evaluation cycle.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Evaluation Cycle.
        /// Request Flow: Client API POST -> EvaluationController.OpenEvaluationCycle() -> IEvaluationService.OpenCycleAsync() -> Database.
        /// Validation Details: OpenCycleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.OpenCycleAsync().
        /// Response Details: Standard ResultArgs holding the number of drafts created with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The cycle and who it covers.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The cycle was opened.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">The academic year is not of the seminary.</response>
        /// <response code="422">The cycle is closed, no seminarian matches, or a template is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.OpenEvaluationCycle)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.OpenEvaluationCycleSummary, Description = SeminarySwaggerOperationDocs.Evaluation.OpenEvaluationCycleDescription)]
        public async Task<IActionResult> OpenEvaluationCycle([FromBody] OpenCycleDTO input)
        {
            return ApiResultArgs(await service.OpenCycleAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts a correction of a released evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Correction.
        /// Request Flow: Client API POST -> EvaluationController.CreateEvaluationCorrection() -> IEvaluationService.CreateCorrectionAsync() -> Database.
        /// Validation Details: EvaluationRefDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.CreateCorrectionAsync().
        /// Response Details: Standard ResultArgs holding the new evaluation id with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The correction was created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, no Formation Decisions group, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">Not released, or a newer version exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.CreateEvaluationCorrection)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.CreateEvaluationCorrectionSummary, Description = SeminarySwaggerOperationDocs.Evaluation.CreateEvaluationCorrectionDescription)]
        public async Task<IActionResult> CreateEvaluationCorrection([FromBody] EvaluationRefDTO input)
        {
            return ApiResultArgs(await service.CreateCorrectionAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Formator's draft.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Draft.
        /// Request Flow: Client API PUT -> EvaluationController.SaveEvaluationDraft() -> IEvaluationService.SaveDraftAsync() -> Database.
        /// Validation Details: EvaluationDraftDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations; the writer is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.SaveDraftAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The draft was saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, not a writer of the draft, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">Not Draft or Sent Back.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.SaveEvaluationDraft)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.SaveEvaluationDraftSummary, Description = SeminarySwaggerOperationDocs.Evaluation.SaveEvaluationDraftDescription)]
        public async Task<IActionResult> SaveEvaluationDraft([FromBody] EvaluationDraftDTO input)
        {
            return ApiResultArgs(await service.SaveDraftAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves and submits the draft for faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit For Faculty Review.
        /// Request Flow: Client API PUT -> EvaluationController.SubmitEvaluation() -> IEvaluationService.SubmitAsync() -> Database.
        /// Validation Details: EvaluationDraftDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations; the writer is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.SubmitAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The draft was submitted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, not a writer of the draft, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">Not Draft or Sent Back, or the self-evaluation is pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.SubmitEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.SubmitEvaluationSummary, Description = SeminarySwaggerOperationDocs.Evaluation.SubmitEvaluationDescription)]
        public async Task<IActionResult> SubmitEvaluation([FromBody] EvaluationDraftDTO input)
        {
            return ApiResultArgs(await service.SubmitAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Waives the self-evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Waive Self-Evaluation.
        /// Request Flow: Client API PUT -> EvaluationController.WaiveSelfEvaluation() -> IEvaluationService.WaiveSelfEvaluationAsync() -> Database.
        /// Validation Details: WaiveSelfEvaluationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.WaiveSelfEvaluationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The self-evaluation was waived.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, no Formation Decisions group, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">Not Draft or Sent Back, or the self-evaluation is not pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.WaiveSelfEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.WaiveSelfEvaluationSummary, Description = SeminarySwaggerOperationDocs.Evaluation.WaiveSelfEvaluationDescription)]
        public async Task<IActionResult> WaiveSelfEvaluation([FromBody] WaiveSelfEvaluationDTO input)
        {
            return ApiResultArgs(await service.WaiveSelfEvaluationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records or replaces the caller's faculty vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote.
        /// Request Flow: Client API PUT -> EvaluationController.VoteOnEvaluation() -> IEvaluationService.VoteAsync() -> Database.
        /// Validation Details: VoteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations; Formator or Faculty is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.VoteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation, the vote and the comment.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The vote was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, not a voter, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">The faculty review is not open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.VoteOnEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.VoteOnEvaluationSummary, Description = SeminarySwaggerOperationDocs.Evaluation.VoteOnEvaluationDescription)]
        public async Task<IActionResult> VoteOnEvaluation([FromBody] VoteDTO input)
        {
            return ApiResultArgs(await service.VoteAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Closes the faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Close Review.
        /// Request Flow: Client API PUT -> EvaluationController.CloseEvaluationReview() -> IEvaluationService.CloseReviewAsync() -> Database.
        /// Validation Details: EvaluationRefDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.CloseReviewAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The review was closed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, no Formation Decisions group, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">The faculty review is not open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.CloseEvaluationReview)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.CloseEvaluationReviewSummary, Description = SeminarySwaggerOperationDocs.Evaluation.CloseEvaluationReviewDescription)]
        public async Task<IActionResult> CloseEvaluationReview([FromBody] EvaluationRefDTO input)
        {
            return ApiResultArgs(await service.CloseReviewAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sends an evaluation back to the Formator.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Back.
        /// Request Flow: Client API PUT -> EvaluationController.SendEvaluationBack() -> IEvaluationService.SendBackAsync() -> Database.
        /// Validation Details: SendBackDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.SendBackAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The evaluation was sent back.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, no Formation Decisions group, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">The faculty review is not closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.SendEvaluationBack)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.SendEvaluationBackSummary, Description = SeminarySwaggerOperationDocs.Evaluation.SendEvaluationBackDescription)]
        public async Task<IActionResult> SendEvaluationBack([FromBody] SendBackDTO input)
        {
            return ApiResultArgs(await service.SendBackAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the Admin's recommendation and signature.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign Evaluation.
        /// Request Flow: Client API PUT -> EvaluationController.SignEvaluation() -> IEvaluationService.SignAsync() -> Database.
        /// Validation Details: SignEvaluationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.SignAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation, the recommendation and the conditions.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The evaluation was signed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, no Formation Decisions group, the caller wrote the draft, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">The faculty review is not closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.SignEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.SignEvaluationSummary, Description = SeminarySwaggerOperationDocs.Evaluation.SignEvaluationDescription)]
        public async Task<IActionResult> SignEvaluation([FromBody] SignEvaluationDTO input)
        {
            return ApiResultArgs(await service.SignAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Releases an evaluation to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release Evaluation.
        /// Request Flow: Client API PUT -> EvaluationController.ReleaseEvaluation() -> IEvaluationService.ReleaseAsync() -> Database.
        /// Validation Details: EvaluationRefDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Evaluations and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.ReleaseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The evaluation was released and locked.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, no Formation Decisions group, or the caller is his spiritual director.</response>
        /// <response code="404">Not an evaluation the caller sees.</response>
        /// <response code="422">Not read by the seminarian, or the consent form is not signed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Evaluations, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.ReleaseEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Evaluation.ReleaseEvaluationSummary, Description = SeminarySwaggerOperationDocs.Evaluation.ReleaseEvaluationDescription)]
        public async Task<IActionResult> ReleaseEvaluation([FromBody] EvaluationRefDTO input)
        {
            return ApiResultArgs(await service.ReleaseAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
