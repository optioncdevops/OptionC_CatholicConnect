namespace CatholicConnect.Donor.API.Controllers.SurveySetting
{
    /// <summary>
    /// API controller for the organisation's Survey Settings (legacy save-survey-setting and fetch-survey-setting, both GETs with the organisation
    /// from the browser; D-B.18, owner answer Q1: an organisation master switch). Admin only, re-checked on the server by DonorRoleAccessFilter;
    /// the organisation is the token's.
    /// Service Responsibility:
    /// - ISurveySettingService reads and saves the two switches and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.SurveySetting.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Admin)]
    public class SurveySettingController(ISurveySettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Admin organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Settings page.
        /// Request Flow: Client API GET -> SurveySettingController.Get() -> ISurveySettingService.GetAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveySettingService.GetAsync().
        /// Response Details: Standard ResultArgs holding a SurveySettingResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.Get)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveySetting.GetSummary, Description = DonorSwaggerOperationDocs.SurveySetting.GetDescription)]
        public async Task<IActionResult> Get()
        {
            return ApiResultArgs(await service.GetAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Admin organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Update of the Survey Settings page.
        /// Request Flow: Client API PUT -> SurveySettingController.Save() -> ISurveySettingService.SaveAsync() -> Database.
        /// Validation Details: SurveySettingDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveySettingService.SaveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The two switches.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The settings were saved.</response>
        /// <response code="400">Not exactly one kind is enabled.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The token has no organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Save)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveySetting.SaveSummary, Description = DonorSwaggerOperationDocs.SurveySetting.SaveDescription)]
        public async Task<IActionResult> Save([FromBody] SurveySettingDTO input)
        {
            return ApiResultArgs(await service.SaveAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
