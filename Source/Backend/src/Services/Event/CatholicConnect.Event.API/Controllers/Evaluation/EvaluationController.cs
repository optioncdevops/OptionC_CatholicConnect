namespace CatholicConnect.Event.API.Controllers.Evaluation
{
    /// <summary>
    /// API controller for the post-event evaluation of the staff of the signed-in user's parish (decision P9-10: a survey of the audience Staff Evaluation). Every action
    /// needs a signed-in user with the right on the Event Evaluations feature: Read Only may read, Read/Write may also answer.
    /// Service Responsibility:
    /// - IEvaluationService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.EventEvaluations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Evaluation.ControllerDescription)]
    public class EvaluationController(IEvaluationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events of the parish with their evaluation counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Evaluations list.
        /// Request Flow: Client API GET -> EvaluationController.GetEvaluations() -> IEvaluationService.GetEvaluationListAsync() -> Database.
        /// Validation Details: EvaluationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Event Evaluations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.GetEvaluationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of EvaluationRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Event Evaluations feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEvaluations)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Evaluation.GetEvaluationsSummary, Description = EventSwaggerOperationDocs.Evaluation.GetEvaluationsDescription)]
        public async Task<IActionResult> GetEvaluations([FromQuery] EvaluationQueryDTO query)
        {
            return ApiResultArgs(await service.GetEvaluationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the results of the evaluation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The results of the Event Evaluations page.
        /// Request Flow: Client API GET -> EvaluationController.GetEventEvaluation() -> IEvaluationService.GetEventEvaluationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Event Evaluations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.GetEventEvaluationAsync().
        /// Response Details: Standard ResultArgs holding an EvaluationReportResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The results of the evaluation.</returns>
        /// <response code="200">The results.</response>
        /// <response code="403">No right on the Event Evaluations feature.</response>
        /// <response code="404">No evaluation form is published for the event or the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventEvaluation)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Evaluation.GetEventEvaluationSummary, Description = EventSwaggerOperationDocs.Evaluation.GetEventEvaluationDescription)]
        public async Task<IActionResult> GetEventEvaluation([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEventEvaluationAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the evaluation form of an event with the signed-in user's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation form of the Event Evaluations page.
        /// Request Flow: Client API GET -> EvaluationController.GetEvaluationForm() -> IEvaluationService.GetEvaluationFormAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Event Evaluations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.GetEvaluationFormAsync().
        /// Response Details: Standard ResultArgs holding an EvaluationFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form and the user's answers.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the Event Evaluations feature.</response>
        /// <response code="404">No evaluation form is published for the event or the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEvaluationForm)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Evaluation.GetEvaluationFormSummary, Description = EventSwaggerOperationDocs.Evaluation.GetEvaluationFormDescription)]
        public async Task<IActionResult> GetEvaluationForm([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEvaluationFormAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the signed-in user's evaluation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the evaluation form (the first save, or an update of the user's own answers).
        /// Request Flow: Client API POST -> EvaluationController.SaveEvaluation() -> IEvaluationService.SaveEvaluationAsync() -> Database.
        /// Validation Details: EvaluationAnswersDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Event Evaluations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEvaluationService.SaveEvaluationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved or updated.</response>
        /// <response code="400">The answers are invalid.</response>
        /// <response code="403">No Read/Write right on the Event Evaluations feature.</response>
        /// <response code="404">No such event or evaluation form in the parish.</response>
        /// <response code="409">The evaluation form is not Published.</response>
        /// <response code="422">A required question is unanswered or an answer is not an allowed option.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveEvaluation)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Evaluation.SaveEvaluationSummary, Description = EventSwaggerOperationDocs.Evaluation.SaveEvaluationDescription)]
        public async Task<IActionResult> SaveEvaluation([FromQuery] int eventId, [FromBody] EvaluationAnswersDTO input)
        {
            return ApiResultArgs(await service.SaveEvaluationAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
