namespace CatholicConnect.Parish.API.Controllers.StoreOrderSetting
{
    /// <summary>
    /// API controller for the order settings of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Order Settings page, feature 118, Admin only by
    /// default): whether members may order, how long an order is held, the limits per member and order and the pickup instructions. Every action needs a signed-in user with the
    /// right on the Store Settings feature (Read for the read, Read/Write for the save); the parish and the user are the token's.
    /// Service Responsibility:
    /// - IStoreOrderSettingService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreOrderSetting.ControllerDescription)]
    public class StoreOrderSettingController(IStoreOrderSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Order Settings page.
        /// Request Flow: Client API GET -> StoreOrderSettingController.GetOrderSettings() -> IStoreOrderSettingService.GetOrderSettingsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Store Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderSettingService.GetOrderSettingsAsync().
        /// Response Details: Standard ResultArgs holding a StoreOrderSettingResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the Store Settings feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetOrderSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrderSetting.GetOrderSettingsSummary, Description = ParishSwaggerOperationDocs.StoreOrderSetting.GetOrderSettingsDescription)]
        public async Task<IActionResult> GetOrderSettings()
        {
            return ApiResultArgs(await service.GetOrderSettingsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Order Settings page.
        /// Request Flow: Client API POST -> StoreOrderSettingController.SaveOrderSettings() -> IStoreOrderSettingService.SaveOrderSettingsAsync() -> Database.
        /// Validation Details: StoreOrderSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Store Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderSettingService.SaveOrderSettingsAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Updated Successfully.", or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the Store Settings feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">A value is out of range.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveOrderSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrderSetting.SaveOrderSettingsSummary, Description = ParishSwaggerOperationDocs.StoreOrderSetting.SaveOrderSettingsDescription)]
        public async Task<IActionResult> SaveOrderSettings([FromBody] StoreOrderSettingDTO input)
        {
            return ApiResultArgs(await service.SaveOrderSettingsAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
