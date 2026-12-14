namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the worship settings of the Parish microservice (menu "Worship Settings", feature 89): the twelve default mass and rehearsal times of
    /// the signed-in parish (P48: they now prefill a new service and a new rehearsal) and its office timings (script 887, shown on My Parish Profile). Every action needs a signed-in user with the right on the feature: Read
    /// Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IWorshipSettingService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.WorshipSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipSetting.ControllerDescription)]
    public class WorshipSettingController(IWorshipSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the worship settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Worship Settings form.
        /// Request Flow: Client API GET -> WorshipSettingController.GetWorshipSetting() -> IWorshipSettingService.GetSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipSettingService.GetSettingAsync().
        /// Response Details: Standard ResultArgs holding WorshipSettingResult (all null and no office timing when none are saved) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipSetting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipSetting.GetWorshipSettingSummary, Description = ParishSwaggerOperationDocs.WorshipSetting.GetWorshipSettingDescription)]
        public async Task<IActionResult> GetWorshipSetting()
        {
            return ApiResultArgs(await service.GetSettingAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the worship settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Worship Settings form.
        /// Request Flow: Client API POST -> WorshipSettingController.SaveWorshipSetting() -> IWorshipSettingService.SaveSettingAsync() -> Database.
        /// Validation Details: WorshipSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipSettingService.SaveSettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The twelve times and the office timings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">An end is not after its start, or an office timing is not valid (day, times, overlap, more than 21).</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">The procedure refused an office timing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveWorshipSetting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipSetting.SaveWorshipSettingSummary, Description = ParishSwaggerOperationDocs.WorshipSetting.SaveWorshipSettingDescription)]
        public async Task<IActionResult> SaveWorshipSetting([FromBody] WorshipSettingDTO input)
        {
            return ApiResultArgs(await service.SaveSettingAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
