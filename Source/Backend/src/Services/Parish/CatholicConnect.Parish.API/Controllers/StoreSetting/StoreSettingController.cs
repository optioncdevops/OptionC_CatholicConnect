namespace CatholicConnect.Parish.API.Controllers.StoreSetting
{
    /// <summary>
    /// API controller for the Virtual Store settings of the Parish microservice (the Store Settings tab, feature 118, the Admin by default): read and save the store
    /// switch, name, contact, notice, display switches and opening hours of the parish. Reading needs a right on the Store Settings feature, saving Read/Write; the parish
    /// and the user are the token's.
    /// Service Responsibility:
    /// - IStoreSettingService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreSetting.ControllerDescription)]
    public class StoreSettingController(IStoreSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Virtual Store settings of the parish with the seven opening hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The Store Settings tab.
        /// Request Flow: Client API GET -> StoreSettingController.GetStoreSetting() -> IStoreSettingService.GetStoreSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Store Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSettingService.GetStoreSettingAsync().
        /// Response Details: Standard ResultArgs holding StoreSettingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the Store Settings feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreSetting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSetting.GetStoreSettingSummary, Description = ParishSwaggerOperationDocs.StoreSetting.GetStoreSettingDescription)]
        public async Task<IActionResult> GetStoreSetting()
        {
            return ApiResultArgs(await service.GetStoreSettingAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the Virtual Store settings and the opening hours of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Store Settings tab.
        /// Request Flow: Client API POST -> StoreSettingController.SaveStoreSetting() -> IStoreSettingService.SaveStoreSettingAsync() -> Database.
        /// Validation Details: StoreSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Store Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSettingService.SaveStoreSettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The settings and the hours.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the Store Settings feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">Prices are shown without a currency.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStoreSetting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSetting.SaveStoreSettingSummary, Description = ParishSwaggerOperationDocs.StoreSetting.SaveStoreSettingDescription)]
        public async Task<IActionResult> SaveStoreSetting([FromBody] StoreSettingDTO input)
        {
            return ApiResultArgs(await service.SaveStoreSettingAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
