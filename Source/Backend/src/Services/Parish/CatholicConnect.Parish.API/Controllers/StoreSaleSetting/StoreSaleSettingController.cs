namespace CatholicConnect.Parish.API.Controllers.StoreSaleSetting
{
    /// <summary>
    /// API controller for the sales settings of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Sales Settings page, feature 118, Admin only by
    /// default): the tax rate, the receipt numbering and footer, the return period and the discount limit of the staff. Every action needs a signed-in user with the right on the
    /// Store Settings feature (Read for the read, Read/Write for the save); the parish and the user are the token's.
    /// Service Responsibility:
    /// - IStoreSaleSettingService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreSaleSetting.ControllerDescription)]
    public class StoreSaleSettingController(IStoreSaleSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sales Settings page.
        /// Request Flow: Client API GET -> StoreSaleSettingController.GetSalesSettings() -> IStoreSaleSettingService.GetSalesSettingsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Store Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleSettingService.GetSalesSettingsAsync().
        /// Response Details: Standard ResultArgs holding a StoreSalesSettingResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the Store Settings feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSalesSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSaleSetting.GetSalesSettingsSummary, Description = ParishSwaggerOperationDocs.StoreSaleSetting.GetSalesSettingsDescription)]
        public async Task<IActionResult> GetSalesSettings()
        {
            return ApiResultArgs(await service.GetSalesSettingsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Sales Settings page.
        /// Request Flow: Client API POST -> StoreSaleSettingController.SaveSalesSettings() -> IStoreSaleSettingService.SaveSalesSettingsAsync() -> Database.
        /// Validation Details: StoreSalesSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Store Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleSettingService.SaveSalesSettingsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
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
        [ActionName(ApiActionName.Parish.SaveSalesSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSaleSetting.SaveSalesSettingsSummary, Description = ParishSwaggerOperationDocs.StoreSaleSetting.SaveSalesSettingsDescription)]
        public async Task<IActionResult> SaveSalesSettings([FromBody] StoreSalesSettingDTO input)
        {
            return ApiResultArgs(await service.SaveSalesSettingsAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
