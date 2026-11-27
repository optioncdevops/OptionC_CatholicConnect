namespace CatholicConnect.Donor.API.Controllers.Survey
{
    /// <summary>
    /// API controller for the survey builder (legacy fetch-survey-details, fetch-admin-survey, save-admin-survey, check-exist-survey,
    /// delete-survey-details and the anonymous image uploads; D-B.13, D-B.14, D-B.15, PHASE.md 1.1). Every action carries its own role,
    /// re-checked on the server by DonorRoleAccessFilter: the organisation's surveys are the Admin's, the default survey the SuperAdmin's, and
    /// the image is read by any role whose scope the procedure checks. The organisation, the creator and the default flag come from the token.
    /// Service Responsibility:
    /// - ISurveyService reads and writes the surveys and their image and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Survey.ControllerDescription)]
    public class SurveyController(ISurveyService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Admin organisation's live event surveys.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey tab of Survey Details.
        /// Request Flow: Client API GET -> SurveyController.GetList() -> ISurveyService.GetListAsync() -> Database.
        /// Validation Details: SurveyQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyListResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (title prefix), sortBy (title, event, created), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.GetListSummary, Description = DonorSwaggerOperationDocs.Survey.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] SurveyQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the events the Admin may create a survey for.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Create Survey.
        /// Request Flow: Client API GET -> SurveyController.GetEventPicker() -> ISurveyService.GetEventPickerAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetEventPickerAsync().
        /// Response Details: Standard ResultArgs holding a list of SurveyEventResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The events.</returns>
        /// <response code="200">The events.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetEventPicker)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.GetEventPickerSummary, Description = DonorSwaggerOperationDocs.Survey.GetEventPickerDescription)]
        public async Task<IActionResult> GetEventPicker()
        {
            return ApiResultArgs(await service.GetEventPickerAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the Admin organisation's events with answers to the default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey tab of Survey Details.
        /// Request Flow: Client API GET -> SurveyController.GetDefaultSurveyEvents() -> ISurveyService.GetDefaultSurveyEventsAsync() -> Database.
        /// Validation Details: SurveyQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetDefaultSurveyEventsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DefaultSurveyEventResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (event name prefix), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetDefaultSurveyEvents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.GetDefaultSurveyEventsSummary, Description = DonorSwaggerOperationDocs.Survey.GetDefaultSurveyEventsDescription)]
        public async Task<IActionResult> GetDefaultSurveyEvents([FromQuery] SurveyQueryDTO query)
        {
            return ApiResultArgs(await service.GetDefaultSurveyEventsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the id of the default survey (0 when none exists).
        /// </summary>
        /// <remarks>
        /// Purpose: The SuperAdmin's Default Survey editor.
        /// Request Flow: Client API GET -> SurveyController.GetDefault() -> ISurveyService.GetDefaultAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetDefaultAsync().
        /// Response Details: Standard ResultArgs holding a DefaultSurveyResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The id.</returns>
        /// <response code="200">The id.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.SuperAdmin)]
        [ActionName(ApiActionName.Donor.GetDefault)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.GetDefaultSummary, Description = DonorSwaggerOperationDocs.Survey.GetDefaultDescription)]
        public async Task<IActionResult> GetDefault()
        {
            return ApiResultArgs(await service.GetDefaultAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a survey of the caller with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor.
        /// Request Flow: Client API GET -> SurveyController.GetById() -> ISurveyService.GetByIdAsync() -> Database.
        /// Validation Details: SurveyKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a SurveyDetailResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">surveyId.</param>
        /// <returns>The survey.</returns>
        /// <response code="200">The survey.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The survey is not the caller's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin, DonorRole.SuperAdmin)]
        [ActionName(ApiActionName.Donor.GetById)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.GetByIdSummary, Description = DonorSwaggerOperationDocs.Survey.GetByIdDescription)]
        public async Task<IActionResult> GetById([FromQuery] SurveyKeyDTO key)
        {
            return ApiResultArgs(await service.GetByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the image of a survey the caller may see as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The survey cards and pages of every role.
        /// Request Flow: Client API GET -> SurveyController.GetImage() -> ISurveyService.GetImageAsync() -> Database and file folder.
        /// Validation Details: SurveyKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; the procedure checks the caller's scope by role.
        /// Service Interaction: Calls ISurveyService.GetImageAsync().
        /// Response Details: The file (image/png, image/jpeg or image/gif), or a ResultArgs with status 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">surveyId.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The image.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller has no Donor app role.</response>
        /// <response code="404">No image, the file is missing, or the survey is out of scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.SuperAdmin, DonorRole.Admin, DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetImage)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.GetImageSummary, Description = DonorSwaggerOperationDocs.Survey.GetImageDescription)]
        public async Task<IActionResult> GetImage([FromQuery] SurveyKeyDTO key)
        {
            return ApiFileResultArgs(await service.GetImageAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an Admin's event survey or the SuperAdmin's default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Survey; the first save of the Default Survey.
        /// Request Flow: Client API POST -> SurveyController.Create() -> ISurveyService.CreateAsync() -> Database.
        /// Validation Details: SurveyCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.CreateAsync().
        /// Response Details: Standard ResultArgs holding a SurveySaveResult with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The title, the event (Admin) and the questions.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The survey was created.</response>
        /// <response code="400">The body is invalid, or an Admin named no event.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The event is not one the Admin may create a survey for.</response>
        /// <response code="409">The title is used, the event has a survey, or the default survey exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Admin, DonorRole.SuperAdmin)]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.CreateSummary, Description = DonorSwaggerOperationDocs.Survey.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] SurveyCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the image of a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The image of the editor.
        /// Request Flow: Client API POST (multipart) -> SurveyController.UploadImage() -> ISurveyService.UploadImageAsync() -> File folder and Database.
        /// Validation Details: SurveyImageDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.UploadImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">surveyId and the file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The image was stored.</response>
        /// <response code="400">No image, too large, or not a PNG, JPG or GIF.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The survey is not the caller's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Admin, DonorRole.SuperAdmin)]
        [ActionName(ApiActionName.Donor.UploadImage)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.UploadImageSummary, Description = DonorSwaggerOperationDocs.Survey.UploadImageDescription)]
        public async Task<IActionResult> UploadImage([FromForm] SurveyImageDTO input)
        {
            return ApiResultArgs(await service.UploadImageAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor.
        /// Request Flow: Client API PUT -> SurveyController.Update() -> ISurveyService.UpdateAsync() -> Database.
        /// Validation Details: SurveyUpdateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The survey, the title and the questions.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The survey was updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The survey or a question is not the caller's.</response>
        /// <response code="409">The title is used by another survey.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [DonorRoleAccess(DonorRole.Admin, DonorRole.SuperAdmin)]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.UpdateSummary, Description = DonorSwaggerOperationDocs.Survey.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] SurveyUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) an Admin's survey that has no answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on Survey Details.
        /// Request Flow: Client API DELETE -> SurveyController.Delete() -> ISurveyService.DeleteAsync() -> Database.
        /// Validation Details: SurveyKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="key">surveyId.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The survey was deleted.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The survey is not the caller's.</response>
        /// <response code="409">The survey has answers.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.Delete)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Survey.DeleteSummary, Description = DonorSwaggerOperationDocs.Survey.DeleteDescription)]
        public async Task<IActionResult> Delete([FromQuery] SurveyKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
