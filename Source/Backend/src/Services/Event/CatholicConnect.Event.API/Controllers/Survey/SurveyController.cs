namespace CatholicConnect.Event.API.Controllers.Survey
{
    /// <summary>
    /// API controller for the event and default surveys of the signed-in user's parish: the builder, the cover image, the results and the share with attendees of an event.
    /// Every action needs a signed-in user with the right on the Surveys feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISurveyService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Surveys)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Survey.ControllerDescription)]
    public class SurveyController(ISurveyService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the surveys of a tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys page (Event Surveys and Default Surveys tabs).
        /// Request Flow: Client API GET -> SurveyController.GetSurveys() -> ISurveyService.GetSurveyListAsync() -> Database.
        /// Validation Details: SurveyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The tab, filters, paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveys)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveysSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveysDescription)]
        public async Task<IActionResult> GetSurveys([FromQuery] SurveyQueryDTO query)
        {
            return ApiResultArgs(await service.GetSurveyListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one survey with its questions, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms of the survey builder.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyById() -> ISurveyService.GetSurveyByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyByIdAsync().
        /// Response Details: Standard ResultArgs holding a SurveyEditResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier, or 0 for the blank form.</param>
        /// <returns>The survey and the events of the parish.</returns>
        /// <response code="200">The survey form.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveyById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveyByIdSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveyByIdDescription)]
        public async Task<IActionResult> GetSurveyById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSurveyByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover image on the survey cards and in the builder.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyImage() -> ISurveyService.GetSurveyImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyImageAsync().
        /// Response Details: The PNG or JPEG file with status 200, or a ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="404">No such survey, or it has no image.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveyImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveyImageSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveyImageDescription)]
        public async Task<IActionResult> GetSurveyImage([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetSurveyImageAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the results of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyResults() -> ISurveyService.GetSurveyResultsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyResultsAsync().
        /// Response Details: Standard ResultArgs holding a SurveyReportResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event of a default survey, or nothing for every event.</param>
        /// <returns>The results.</returns>
        /// <response code="200">The results.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveyResults)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveyResultsSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveyResultsDescription)]
        public async Task<IActionResult> GetSurveyResults([FromQuery] int id, [FromQuery] int? eventId)
        {
            return ApiResultArgs(await service.GetSurveyResultsAsync(id, eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the text answers of a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers of the Survey Results page.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyTextAnswers() -> ISurveyService.GetSurveyTextAnswersAsync() -> Database.
        /// Validation Details: SurveyTextAnswerQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyTextAnswersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyTextAnswerResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The survey, question, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveyTextAnswers)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveyTextAnswersSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveyTextAnswersDescription)]
        public async Task<IActionResult> GetSurveyTextAnswers([FromQuery] SurveyTextAnswerQueryDTO query)
        {
            return ApiResultArgs(await service.GetSurveyTextAnswersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the respondents of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The respondent list of the Survey Results page.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyRespondents() -> ISurveyService.GetSurveyRespondentsAsync() -> Database.
        /// Validation Details: SurveyRespondentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyRespondentsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyRespondentResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveyRespondents)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveyRespondentsSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveyRespondentsDescription)]
        public async Task<IActionResult> GetSurveyRespondents([FromQuery] SurveyRespondentQueryDTO query)
        {
            return ApiResultArgs(await service.GetSurveyRespondentsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the attendees who were sent a survey and have not answered it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Not Answered" list of the Survey Results page.
        /// Request Flow: Client API GET -> SurveyController.GetSurveyPending() -> ISurveyService.GetSurveyPendingAsync() -> Database.
        /// Validation Details: SurveyPendingQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetSurveyPendingAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyPendingResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Surveys feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSurveyPending)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.GetSurveyPendingSummary, Description = EventSwaggerOperationDocs.Survey.GetSurveyPendingDescription)]
        public async Task<IActionResult> GetSurveyPending([FromQuery] SurveyPendingQueryDTO query)
        {
            return ApiResultArgs(await service.GetSurveyPendingAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the survey builder.
        /// Request Flow: Client API POST -> SurveyController.SaveSurvey() -> ISurveyService.AddSurveyAsync() -> Database.
        /// Validation Details: SurveyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.AddSurveyAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The new survey identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="409">The title is used or the parish has 200 surveys of this kind.</response>
        /// <response code="422">The event is not an event of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveSurvey)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.SaveSurveySummary, Description = EventSwaggerOperationDocs.Survey.SaveSurveyDescription)]
        public async Task<IActionResult> SaveSurvey([FromBody] SurveyDTO input)
        {
            return ApiResultArgs(await service.AddSurveyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the cover image of a survey, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The image field of the survey builder.
        /// Request Flow: Client API POST (multipart, part "file") -> SurveyController.UploadSurveyImage() -> ISurveyService.UploadSurveyImageAsync() -> Database and file folder.
        /// Validation Details: SurveyImageDTOValidator runs before the action (type, signature, size); FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.UploadSurveyImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The file is missing, too large or not a PNG or JPEG image.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadSurveyImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.UploadSurveyImageSummary, Description = EventSwaggerOperationDocs.Survey.UploadSurveyImageDescription)]
        public async Task<IActionResult> UploadSurveyImage([FromQuery] int id, [FromForm] SurveyImageDTO input)
        {
            return ApiResultArgs(await service.UploadSurveyImageAsync(id, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Shares a survey with attendees of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Share dialog of the Surveys page.
        /// Request Flow: Client API POST -> SurveyController.ShareSurvey() -> ISurveyService.ShareSurveyAsync() -> Database.
        /// Validation Details: SurveyShareDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.ShareSurveyAsync().
        /// Response Details: Standard ResultArgs holding a SurveyShareResult with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendees, subject and message.</param>
        /// <returns>The number recorded and the status.</returns>
        /// <response code="200">Recorded.</response>
        /// <response code="400">The attendees, subject or message are invalid.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey or event in the parish.</response>
        /// <response code="409">The survey is not Published.</response>
        /// <response code="422">An attendee is not of the event, or none has an e-mail address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.ShareSurvey)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.ShareSurveySummary, Description = EventSwaggerOperationDocs.Survey.ShareSurveyDescription)]
        public async Task<IActionResult> ShareSurvey([FromQuery] int id, [FromQuery] int eventId, [FromBody] SurveyShareDTO input)
        {
            return ApiResultArgs(await service.ShareSurveyAsync(id, eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the survey builder.
        /// Request Flow: Client API PUT -> SurveyController.UpdateSurvey() -> ISurveyService.UpdateSurveyAsync() -> Database.
        /// Validation Details: SurveyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.UpdateSurveyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="409">The title is used, or the survey has answers and its structure would change.</response>
        /// <response code="422">The event is not an event of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateSurvey)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.UpdateSurveySummary, Description = EventSwaggerOperationDocs.Survey.UpdateSurveyDescription)]
        public async Task<IActionResult> UpdateSurvey([FromQuery] int id, [FromBody] SurveyDTO input)
        {
            return ApiResultArgs(await service.UpdateSurveyAsync(id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the status of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Draft, Published and Closed actions of the survey list.
        /// Request Flow: Client API PUT -> SurveyController.SetSurveyStatus() -> ISurveyService.SetSurveyStatusAsync() -> Database.
        /// Validation Details: SurveyStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.SetSurveyStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The survey (id) and the new status (status), both from the query string.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The status is invalid.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetSurveyStatus)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.SetSurveyStatusSummary, Description = EventSwaggerOperationDocs.Survey.SetSurveyStatusDescription)]
        public async Task<IActionResult> SetSurveyStatus([FromQuery] SurveyStatusDTO input)
        {
            return ApiResultArgs(await service.SetSurveyStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a survey.
        /// Request Flow: Client API DELETE -> SurveyController.DeleteSurvey() -> ISurveyService.DeleteSurveyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.DeleteSurveyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSurvey)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.DeleteSurveySummary, Description = EventSwaggerOperationDocs.Survey.DeleteSurveyDescription)]
        public async Task<IActionResult> DeleteSurvey([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSurveyAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the image field.
        /// Request Flow: Client API DELETE -> SurveyController.DeleteSurveyImage() -> ISurveyService.DeleteSurveyImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.DeleteSurveyImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSurveyImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.DeleteSurveyImageSummary, Description = EventSwaggerOperationDocs.Survey.DeleteSurveyImageDescription)]
        public async Task<IActionResult> DeleteSurveyImage([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSurveyImageAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes one question, with its options, of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of one question in the survey builder.
        /// Request Flow: Client API DELETE -> SurveyController.DeleteSurveyQuestion() -> ISurveyService.DeleteSurveyQuestionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Surveys feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.DeleteSurveyQuestionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Surveys feature.</response>
        /// <response code="404">No such survey or question in the parish.</response>
        /// <response code="409">The survey already has answers.</response>
        /// <response code="422">The survey would be left without a question.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSurveyQuestion)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Survey.DeleteSurveyQuestionSummary, Description = EventSwaggerOperationDocs.Survey.DeleteSurveyQuestionDescription)]
        public async Task<IActionResult> DeleteSurveyQuestion([FromQuery] int id, [FromQuery] int questionId)
        {
            return ApiResultArgs(await service.DeleteSurveyQuestionAsync(id, questionId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
