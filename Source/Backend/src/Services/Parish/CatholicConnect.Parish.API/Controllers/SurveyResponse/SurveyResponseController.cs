namespace CatholicConnect.Parish.API.Controllers.SurveyResponse
{
    /// <summary>
    /// API controller for the Survey Form of the Parish microservice (menu "Survey Form", feature 90): the open surveys of the parish, the form of one and the
    /// caller's answers, once per survey. Every action needs a signed-in user with a right on the feature; reading is enough to send answers (a parishioner
    /// with Read Only answers, as in the legacy form).
    /// Service Responsibility:
    /// - ISurveyResponseService applies the business rules and returns ResultArgs; the parish and the person answering are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.SurveyForm)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.SurveyResponse.ControllerDescription)]
    public class SurveyResponseController(ISurveyResponseService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open surveys with the caller's answered flag.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Form list.
        /// Request Flow: Client API GET -> SurveyResponseController.GetOpenSurveys() -> ISurveyResponseService.GetOpenSurveysAsync() -> Database.
        /// Validation Details: OpenSurveyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyResponseService.GetOpenSurveysAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OpenSurveyResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetOpenSurveys)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SurveyResponse.GetOpenSurveysSummary, Description = ParishSwaggerOperationDocs.SurveyResponse.GetOpenSurveysDescription)]
        public async Task<IActionResult> GetOpenSurveys([FromQuery] OpenSurveyQueryDTO query)
        {
            return ApiResultArgs(await service.GetOpenSurveysAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the form of one open survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Form of one survey.
        /// Request Flow: Client API GET -> SurveyResponseController.GetSurveyForm() -> ISurveyResponseService.GetFormAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyResponseService.GetFormAsync().
        /// Response Details: Standard ResultArgs holding SurveyFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form, with whether the caller answered it.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The survey is not open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSurveyForm)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SurveyResponse.GetSurveyFormSummary, Description = ParishSwaggerOperationDocs.SurveyResponse.GetSurveyFormDescription)]
        public async Task<IActionResult> GetSurveyForm([FromQuery] int surveyId)
        {
            return ApiResultArgs(await service.GetFormAsync(surveyId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers to one open survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Send the Survey Form.
        /// Request Flow: Client API POST -> SurveyResponseController.SaveSurveyResponse() -> ISurveyResponseService.SaveAsync() -> Database.
        /// Validation Details: SurveyResponseDTOValidator runs before the action; FeatureAccessFilter checks a right on the feature (reading is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyResponseService.SaveAsync().
        /// Response Details: Standard ResultArgs holding the new response id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The outcome and the new response identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The answers are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The survey is not open.</response>
        /// <response code="409">The caller answered the survey already.</response>
        /// <response code="422">The answers do not fit the questions, miss a required question, or are none.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSurveyResponse)]
        [FeatureAccess(ParishFeature.SurveyForm, ReadIsEnough = true)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SurveyResponse.SaveSurveyResponseSummary, Description = ParishSwaggerOperationDocs.SurveyResponse.SaveSurveyResponseDescription)]
        public async Task<IActionResult> SaveSurveyResponse([FromBody] SurveyResponseDTO input)
        {
            return ApiResultArgs(await service.SaveAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
