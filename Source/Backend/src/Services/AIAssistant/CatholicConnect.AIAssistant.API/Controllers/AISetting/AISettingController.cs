namespace CatholicConnect.AIAssistant.API.Controllers.AISetting
{
    /// <summary>
    /// API controller for the AI Settings page of the Acutis portal (menu feature "AI Settings", id 27): the tuning values of the AI chat that are kept in the database, common to every provider and key.
    /// Every action needs a signed-in Acutis staff user with the right on the page: Read Only may read, Read/Write may also save and reset. The three security pins (AllowedProviderHosts,
    /// AllowedReplyHosts, AnthropicBaseUrl) are not part of the page and stay in appsettings.
    /// Service Responsibility:
    /// - IAISettingService validates every value against the catalog on the server, saves the values and refreshes the values the running service uses; the staff user of a change is the signed-in user,
    ///   never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Settings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AISetting.ControllerDescription)]
    public class AISettingController(IAISettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every setting of the page with its current value, its default and whether it is overridden.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the AI Settings page: one field per setting, built from this list.
        /// Request Flow: Client API GET -> AISettingController.GetAISettingList() -> IAISettingService.GetAISettingListAsync() -> Database.
        /// Validation Details: None; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAISettingService.GetAISettingListAsync().
        /// Response Details: Standard ResultArgs holding the list of AISettingResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The settings in the order the page shows them.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAISettingList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISetting.GetAISettingListSummary, Description = AIAssistantSwaggerOperationDocs.AISetting.GetAISettingListDescription)]
        public async Task<IActionResult> GetAISettingList()
        {
            return ApiResultArgs(await service.GetAISettingListAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings that were changed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Changes button of the AI Settings page.
        /// Request Flow: Client API PUT -> AISettingController.UpdateAISettings() -> IAISettingService.UpdateAISettingListAsync() -> Database.
        /// Validation Details: AISettingUpdateDTOValidator runs before the action (at least one setting, each code once, a known code, a value of the right type and range); StaffAccessFilter checks the
        /// token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAISettingService.UpdateAISettingListAsync().
        /// Response Details: Standard ResultArgs with "Saved successfully." and status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The codes and the new values.</param>
        /// <returns>The standard saved message.</returns>
        /// <response code="200">The settings were saved.</response>
        /// <response code="400">A code or a value is not valid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAISettings)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISetting.UpdateAISettingsSummary, Description = AIAssistantSwaggerOperationDocs.AISetting.UpdateAISettingsDescription)]
        public async Task<IActionResult> UpdateAISettings([FromBody] AISettingUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAISettingListAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Resets one setting to its default.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset To Default button of one setting.
        /// Request Flow: Client API DELETE -> AISettingController.ResetAISetting() -> IAISettingService.ResetAISettingAsync() -> Database.
        /// Validation Details: AISettingCodeDTOValidator runs before the action (a known code); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAISettingService.ResetAISettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The setting code.</param>
        /// <returns>The reset message.</returns>
        /// <response code="200">The setting uses its default value.</response>
        /// <response code="400">The code is not a setting of the page.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.AIAssistant.ResetAISetting)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISetting.ResetAISettingSummary, Description = AIAssistantSwaggerOperationDocs.AISetting.ResetAISettingDescription)]
        public async Task<IActionResult> ResetAISetting([FromQuery] AISettingCodeDTO input)
        {
            return ApiResultArgs(await service.ResetAISettingAsync(input), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Resets every setting to its default.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset All To Defaults button of the AI Settings page.
        /// Request Flow: Client API DELETE -> AISettingController.ResetAISettingList() -> IAISettingService.ResetAISettingListAsync() -> Database.
        /// Validation Details: None; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAISettingService.ResetAISettingListAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The reset message.</returns>
        /// <response code="200">Every setting uses its default value.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.AIAssistant.ResetAISettingList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISetting.ResetAISettingListSummary, Description = AIAssistantSwaggerOperationDocs.AISetting.ResetAISettingListDescription)]
        public async Task<IActionResult> ResetAISettingList()
        {
            return ApiResultArgs(await service.ResetAISettingListAsync(), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
