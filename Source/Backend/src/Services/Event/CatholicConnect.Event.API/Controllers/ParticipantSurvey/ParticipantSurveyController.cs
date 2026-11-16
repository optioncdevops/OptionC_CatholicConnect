namespace CatholicConnect.Event.API.Controllers.ParticipantSurvey
{
    /// <summary>
    /// API controller of the surveys of the signed-in participant in the Event microservice. Every action needs a participant token (the Participant scheme, decision P5-1;
    /// a staff token is refused); the participant is the one of the token, never a value of the request, and answers a survey once per event through a Confirmed booking.
    /// Service Responsibility:
    /// - IParticipantSurveyService checks the booking, applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.ParticipantSurvey.ControllerDescription)]
    public class ParticipantSurveyController(IParticipantSurveyService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys a participant may answer for a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys list of a booking in My Events.
        /// Request Flow: Client API GET -> ParticipantSurveyController.GetMySurveys() -> IParticipantSurveyService.GetMySurveyListAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantSurveyService.GetMySurveyListAsync().
        /// Response Details: Standard ResultArgs holding a MySurveyListResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The surveys of the booking.</returns>
        /// <response code="200">The surveys.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such Confirmed booking of the participant.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetMySurveys)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantSurvey.GetMySurveysSummary, Description = EventSwaggerOperationDocs.ParticipantSurvey.GetMySurveysDescription)]
        public async Task<IActionResult> GetMySurveys([FromQuery] int bookingId)
        {
            return ApiResultArgs(await service.GetMySurveyListAsync(bookingId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one survey of a Confirmed booking with the participant's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey (read only once answered).
        /// Request Flow: Client API GET -> ParticipantSurveyController.GetMySurvey() -> IParticipantSurveyService.GetMySurveyAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantSurveyService.GetMySurveyAsync().
        /// Response Details: Standard ResultArgs holding a SurveyFormResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The survey and the participant's answers.</returns>
        /// <response code="200">The form.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such Confirmed booking of the participant, or no such open or answered survey.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetMySurvey)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantSurvey.GetMySurveySummary, Description = EventSwaggerOperationDocs.ParticipantSurvey.GetMySurveyDescription)]
        public async Task<IActionResult> GetMySurvey([FromQuery] int bookingId, [FromQuery] int surveyId)
        {
            return ApiResultArgs(await service.GetMySurveyAsync(bookingId, surveyId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cover image of a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover image of a participant survey.
        /// Request Flow: Client API GET -> ParticipantSurveyController.GetMySurveyImage() -> IParticipantSurveyService.GetMySurveyImageAsync() -> Database and file folder.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantSurveyService.GetMySurveyImageAsync().
        /// Response Details: The PNG or JPEG file with status 200, or a ResultArgs with 401, 404, 500.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such Confirmed booking of the participant, or the survey has no image.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetMySurveyImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantSurvey.GetMySurveyImageSummary, Description = EventSwaggerOperationDocs.ParticipantSurvey.GetMySurveyImageDescription)]
        public async Task<IActionResult> GetMySurveyImage([FromQuery] int bookingId, [FromQuery] int surveyId)
        {
            return ApiFileResultArgs(await service.GetMySurveyImageAsync(bookingId, surveyId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a participant's answers to a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey.
        /// Request Flow: Client API POST -> ParticipantSurveyController.SaveMySurvey() -> IParticipantSurveyService.SaveMySurveyAsync() -> Database.
        /// Validation Details: SurveyAnswersDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantSurveyService.SaveMySurveyAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The answers.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The answers are invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such Confirmed booking of the participant, or no such survey.</response>
        /// <response code="409">The survey is already answered, or it is not open.</response>
        /// <response code="422">A required question is unanswered or an answer is not an allowed option.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveMySurvey)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantSurvey.SaveMySurveySummary, Description = EventSwaggerOperationDocs.ParticipantSurvey.SaveMySurveyDescription)]
        public async Task<IActionResult> SaveMySurvey([FromQuery] int bookingId, [FromQuery] int surveyId, [FromBody] SurveyAnswersDTO input)
        {
            return ApiResultArgs(await service.SaveMySurveyAsync(bookingId, surveyId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
