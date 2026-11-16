namespace CatholicConnect.Event.API.Controllers.Registration
{
    /// <summary>
    /// API controller for the registration settings and the registration form (custom questions) of an event of the signed-in user's parish. Every action needs a
    /// signed-in user with the right on the Registration Form feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IRegistrationService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.RegistrationForm)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Registration.ControllerDescription)]
    public class RegistrationController(IRegistrationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the registration settings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Settings page.
        /// Request Flow: Client API GET -> RegistrationController.GetRegistrationSettings() -> IRegistrationService.GetRegistrationSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Registration Form feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.GetRegistrationSettingAsync().
        /// Response Details: Standard ResultArgs holding a RegistrationSettingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the Registration Form feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRegistrationSettings)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Registration.GetRegistrationSettingsSummary, Description = EventSwaggerOperationDocs.Registration.GetRegistrationSettingsDescription)]
        public async Task<IActionResult> GetRegistrationSettings([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetRegistrationSettingAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the registration form of an event with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Form page.
        /// Request Flow: Client API GET -> RegistrationController.GetRegistrationForm() -> IRegistrationService.GetRegistrationFormAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Registration Form feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.GetRegistrationFormAsync().
        /// Response Details: Standard ResultArgs holding a RegistrationFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the Registration Form feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRegistrationForm)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Registration.GetRegistrationFormSummary, Description = EventSwaggerOperationDocs.Registration.GetRegistrationFormDescription)]
        public async Task<IActionResult> GetRegistrationForm([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetRegistrationFormAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the registration settings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Settings page.
        /// Request Flow: Client API PUT -> RegistrationController.SaveRegistrationSettings() -> IRegistrationService.SaveRegistrationSettingAsync() -> Database.
        /// Validation Details: RegistrationSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Registration Form feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.SaveRegistrationSettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Registration Form feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="422">The registration period ends after the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SaveRegistrationSettings)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Registration.SaveRegistrationSettingsSummary, Description = EventSwaggerOperationDocs.Registration.SaveRegistrationSettingsDescription)]
        public async Task<IActionResult> SaveRegistrationSettings([FromQuery] int eventId, [FromBody] RegistrationSettingDTO input)
        {
            return ApiResultArgs(await service.SaveRegistrationSettingAsync(eventId, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the registration form of an event whole.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Form page.
        /// Request Flow: Client API PUT -> RegistrationController.SaveRegistrationForm() -> IRegistrationService.SaveRegistrationFormAsync() -> Database.
        /// Validation Details: RegistrationFormDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Registration Form feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.SaveRegistrationFormAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Registration Form feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed or the Registration Form module is off.</response>
        /// <response code="422">A question is not of the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SaveRegistrationForm)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Registration.SaveRegistrationFormSummary, Description = EventSwaggerOperationDocs.Registration.SaveRegistrationFormDescription)]
        public async Task<IActionResult> SaveRegistrationForm([FromQuery] int eventId, [FromBody] RegistrationFormDTO input)
        {
            return ApiResultArgs(await service.SaveRegistrationFormAsync(eventId, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question of the registration form of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a question.
        /// Request Flow: Client API DELETE -> RegistrationController.DeleteRegistrationQuestion() -> IRegistrationService.DeleteRegistrationQuestionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Registration Form feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.DeleteRegistrationQuestionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Registration Form feature.</response>
        /// <response code="404">No such question of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Registration Form module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteRegistrationQuestion)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Registration.DeleteRegistrationQuestionSummary, Description = EventSwaggerOperationDocs.Registration.DeleteRegistrationQuestionDescription)]
        public async Task<IActionResult> DeleteRegistrationQuestion([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteRegistrationQuestionAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
