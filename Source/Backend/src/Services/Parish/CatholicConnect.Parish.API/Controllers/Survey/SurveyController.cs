namespace CatholicConnect.Parish.API.Controllers.Survey
{
    /// <summary>
    /// API controller for the surveys of the Parish microservice (menu "Survey", feature 87): the surveys (the legacy survey categories) and their questions
    /// with the options of a choice question. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISurveyService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Surveys)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Survey.ControllerDescription)]
    public class SurveyController(ISurveyService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the surveys.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey grid (server-side paging, search, sort).
        /// Request Flow: Client API GET -> SurveyController.GetSurveys() -> ISurveyService.GetSurveysAsync() -> Database.
        /// Validation Details: SurveyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveysAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurveys)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.GetSurveysSummary, Description = ParishSwaggerOperationDocs.Survey.GetSurveysDescription)]
        public async Task<IActionResult> GetSurveys([FromQuery] SurveyQueryDTO query)
        {
            return ApiResultArgs(await service.GetSurveysAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> SurveyController.GetSurvey() -> ISurveyService.GetSurveyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyAsync().
        /// Response Details: Standard ResultArgs holding SurveyResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The survey.</returns>
        /// <response code="200">The survey.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurvey)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.GetSurveySummary, Description = ParishSwaggerOperationDocs.Survey.GetSurveyDescription)]
        public async Task<IActionResult> GetSurvey([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSurveyAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the questions of one survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Questions card of the survey form.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyQuestions() -> ISurveyService.GetQuestionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetQuestionsAsync().
        /// Response Details: Standard ResultArgs holding the questions with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The questions by order.</returns>
        /// <response code="200">The questions (none for a survey of another parish).</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurveyQuestions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.GetSurveyQuestionsSummary, Description = ParishSwaggerOperationDocs.Survey.GetSurveyQuestionsDescription)]
        public async Task<IActionResult> GetSurveyQuestions([FromQuery] int surveyId)
        {
            return ApiResultArgs(await service.GetQuestionsAsync(surveyId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one question with its options.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a question.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyQuestion() -> ISurveyService.GetQuestionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetQuestionAsync().
        /// Response Details: Standard ResultArgs holding SurveyQuestionResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The question identifier.</param>
        /// <returns>The question.</returns>
        /// <response code="200">The question.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such question in a survey of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurveyQuestion)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.GetSurveyQuestionSummary, Description = ParishSwaggerOperationDocs.Survey.GetSurveyQuestionDescription)]
        public async Task<IActionResult> GetSurveyQuestion([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetQuestionAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the results of one survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyResults() -> ISurveyService.GetResultsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetResultsAsync().
        /// Response Details: Standard ResultArgs holding SurveyResultsResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The results.</returns>
        /// <response code="200">The response count and the counts of each question and option.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurveyResults)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.GetSurveyResultsSummary, Description = ParishSwaggerOperationDocs.Survey.GetSurveyResultsDescription)]
        public async Task<IActionResult> GetSurveyResults([FromQuery] int surveyId)
        {
            return ApiResultArgs(await service.GetResultsAsync(surveyId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the text answers of one question.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers grid of a question on the Survey Results page.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyTextAnswers() -> ISurveyService.GetTextAnswersAsync() -> Database.
        /// Validation Details: SurveyTextAnswerQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetTextAnswersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyTextAnswerResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The question and the paging values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page (empty for a question of another parish).</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurveyTextAnswers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.GetSurveyTextAnswersSummary, Description = ParishSwaggerOperationDocs.Survey.GetSurveyTextAnswersDescription)]
        public async Task<IActionResult> GetSurveyTextAnswers([FromQuery] SurveyTextAnswerQueryDTO query)
        {
            return ApiResultArgs(await service.GetTextAnswersAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> SurveyController.SaveSurvey() -> ISurveyService.AddSurveyAsync() -> Database.
        /// Validation Details: SurveyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.AddSurveyAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSurvey)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.SaveSurveySummary, Description = ParishSwaggerOperationDocs.Survey.SaveSurveyDescription)]
        public async Task<IActionResult> SaveSurvey([FromBody] SurveyDTO input)
        {
            return ApiResultArgs(await service.AddSurveyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a question to a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a question.
        /// Request Flow: Client API POST -> SurveyController.SaveSurveyQuestion() -> ISurveyService.AddQuestionAsync() -> Database.
        /// Validation Details: SurveyQuestionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.AddQuestionAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The question with its options.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="409">The question exists in the survey.</response>
        /// <response code="422">The options do not fit the field type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSurveyQuestion)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.SaveSurveyQuestionSummary, Description = ParishSwaggerOperationDocs.Survey.SaveSurveyQuestionDescription)]
        public async Task<IActionResult> SaveSurveyQuestion([FromBody] SurveyQuestionDTO input)
        {
            return ApiResultArgs(await service.AddQuestionAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> SurveyController.UpdateSurvey() -> ISurveyService.UpdateSurveyAsync() -> Database.
        /// Validation Details: SurveyUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.UpdateSurveyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateSurvey)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.UpdateSurveySummary, Description = ParishSwaggerOperationDocs.Survey.UpdateSurveyDescription)]
        public async Task<IActionResult> UpdateSurvey([FromBody] SurveyUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateSurveyAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates a question and its options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a question.
        /// Request Flow: Client API PUT -> SurveyController.UpdateSurveyQuestion() -> ISurveyService.UpdateQuestionAsync() -> Database.
        /// Validation Details: SurveyQuestionUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.UpdateQuestionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The question with its identifier and options.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such question in a survey of the parish.</response>
        /// <response code="409">The question exists in the survey.</response>
        /// <response code="422">The options do not fit the field type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateSurveyQuestion)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.UpdateSurveyQuestionSummary, Description = ParishSwaggerOperationDocs.Survey.UpdateSurveyQuestionDescription)]
        public async Task<IActionResult> UpdateSurveyQuestion([FromBody] SurveyQuestionUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateQuestionAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> SurveyController.DeleteSurvey() -> ISurveyService.DeleteSurveyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.DeleteSurveyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteSurvey)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.DeleteSurveySummary, Description = ParishSwaggerOperationDocs.Survey.DeleteSurveyDescription)]
        public async Task<IActionResult> DeleteSurvey([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSurveyAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Questions card.
        /// Request Flow: Client API DELETE -> SurveyController.DeleteSurveyQuestion() -> ISurveyService.DeleteQuestionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.DeleteQuestionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The question identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such question in a survey of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteSurveyQuestion)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Survey.DeleteSurveyQuestionSummary, Description = ParishSwaggerOperationDocs.Survey.DeleteSurveyQuestionDescription)]
        public async Task<IActionResult> DeleteSurveyQuestion([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteQuestionAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
