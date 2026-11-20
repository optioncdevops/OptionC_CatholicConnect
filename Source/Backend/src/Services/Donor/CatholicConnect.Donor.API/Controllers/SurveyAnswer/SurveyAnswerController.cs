namespace CatholicConnect.Donor.API.Controllers.SurveyAnswer
{
    /// <summary>
    /// API controller for a donor's survey answers (legacy fetch-admin-survey with UserId, save-donor-survey, fetch-donor-survey and
    /// fetch-donor-view-survey, every one with the donor from the browser; D-B.16). Donor only, re-checked on the server by
    /// DonorRoleAccessFilter; the donor is the token's.
    /// Service Responsibility:
    /// - ISurveyAnswerService reads the survey offered for an event and the donor's answers, saves his answers, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.SurveyAnswer.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Donor)]
    public class SurveyAnswerController(ISurveyAnswerService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the survey offered to the caller for an event (no data when nothing is offered).
        /// </summary>
        /// <remarks>
        /// Purpose: The post-donation survey dialog of Make Donation.
        /// Request Flow: Client API GET -> SurveyAnswerController.GetForEvent() -> ISurveyAnswerService.GetForEventAsync() -> Database.
        /// Validation Details: SurveyEventDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyAnswerService.GetForEventAsync().
        /// Response Details: Standard ResultArgs holding a SurveyToAnswerResult or null with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">eventId.</param>
        /// <returns>The survey, or null.</returns>
        /// <response code="200">The survey, or null when nothing is offered.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller may not see the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetForEvent)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyAnswer.GetForEventSummary, Description = DonorSwaggerOperationDocs.SurveyAnswer.GetForEventDescription)]
        public async Task<IActionResult> GetForEvent([FromQuery] SurveyEventDTO key)
        {
            return ApiResultArgs(await service.GetForEventAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the surveys the caller answered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor's Survey page.
        /// Request Flow: Client API GET -> SurveyAnswerController.GetMine() -> ISurveyAnswerService.GetMineAsync() -> Database.
        /// Validation Details: SurveyQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyAnswerService.GetMineAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyHeaderResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (title prefix), sortBy (event, title), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetMine)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyAnswer.GetMineSummary, Description = DonorSwaggerOperationDocs.SurveyAnswer.GetMineDescription)]
        public async Task<IActionResult> GetMine([FromQuery] SurveyQueryDTO query)
        {
            return ApiResultArgs(await service.GetMineAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the caller's answers of one survey and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only view of the donor's Survey page.
        /// Request Flow: Client API GET -> SurveyAnswerController.GetMyAnswers() -> ISurveyAnswerService.GetMyAnswersAsync() -> Database.
        /// Validation Details: SurveyAnswerKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyAnswerService.GetMyAnswersAsync().
        /// Response Details: Standard ResultArgs holding a SurveyToAnswerResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">surveyId and eventId.</param>
        /// <returns>The survey with the answers.</returns>
        /// <response code="200">The survey with the answers.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller has no answer to the survey for the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetMyAnswers)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyAnswer.GetMyAnswersSummary, Description = DonorSwaggerOperationDocs.SurveyAnswer.GetMyAnswersDescription)]
        public async Task<IActionResult> GetMyAnswers([FromQuery] SurveyAnswerKeyDTO key)
        {
            return ApiResultArgs(await service.GetMyAnswersAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit of the survey dialog and of the survey page.
        /// Request Flow: Client API POST -> SurveyAnswerController.Save() -> ISurveyAnswerService.SaveAsync() -> Database.
        /// Validation Details: SurveyAnswerSaveDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyAnswerService.SaveAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The survey, the event and the answers.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The answers were saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The survey is not offered or shared for the event, or a question or option is not of it.</response>
        /// <response code="409">The caller answered the survey for the event already.</response>
        /// <response code="422">An answer does not fit its question.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Save)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyAnswer.SaveSummary, Description = DonorSwaggerOperationDocs.SurveyAnswer.SaveDescription)]
        public async Task<IActionResult> Save([FromBody] SurveyAnswerSaveDTO input)
        {
            return ApiResultArgs(await service.SaveAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
