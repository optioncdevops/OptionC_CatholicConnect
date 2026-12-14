namespace CatholicConnect.Parish.API.Controllers.ParishSetting
{
    /// <summary>
    /// API controller for the General Settings page of the Parish microservice (menu feature "General Settings"): the optional id and register prefixes, the Member
    /// Portal switches and the banner images (the public registration switch is set on New Registrations, script 867) of the signed-in user's parish. Every
    /// action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IParishSettingService applies the business rules, stores the banner files and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.GeneralSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishSetting.ControllerDescription)]
    public class ParishSettingController(IParishSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings and the banners of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: Client API GET -> ParishSettingController.GetSetting() -> IParishSettingService.GetSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishSettingService.GetSettingAsync().
        /// Response Details: Standard ResultArgs holding a ParishSettingDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The settings and banners.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSetting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishSetting.GetSettingSummary, Description = ParishSwaggerOperationDocs.ParishSetting.GetSettingDescription)]
        public async Task<IActionResult> GetSetting()
        {
            return ApiResultArgs(await service.GetSettingAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one banner of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the General Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> ParishSettingController.GetBanner() -> IParishSettingService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishSettingService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The banner identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such banner in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBanner)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishSetting.GetBannerSummary, Description = ParishSwaggerOperationDocs.ParishSetting.GetBannerDescription)]
        public async Task<IActionResult> GetBanner([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads a banner image of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of the General Settings page.
        /// Request Flow: Client API POST (multipart) -> ParishSettingController.SaveBanner() -> IParishSettingService.AddBannerAsync() -> File folder and Database.
        /// Validation Details: BannerDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishSettingService.AddBannerAsync().
        /// Response Details: Standard ResultArgs holding the new banner id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The image file.</param>
        /// <returns>The new banner identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The parish already has the most banners allowed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveBanner)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishSetting.SaveBannerSummary, Description = ParishSwaggerOperationDocs.ParishSetting.SaveBannerDescription)]
        public async Task<IActionResult> SaveBanner([FromForm] BannerDTO input)
        {
            return ApiResultArgs(await service.AddBannerAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the General Settings form.
        /// Request Flow: Client API PUT -> ParishSettingController.SaveSetting() -> IParishSettingService.SaveSettingAsync() -> Database.
        /// Validation Details: ParishSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishSettingService.SaveSettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveSetting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishSetting.SaveSettingSummary, Description = ParishSwaggerOperationDocs.ParishSetting.SaveSettingDescription)]
        public async Task<IActionResult> SaveSetting([FromBody] ParishSettingDTO input)
        {
            return ApiResultArgs(await service.SaveSettingAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner of the parish and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner on the General Settings page.
        /// Request Flow: Client API DELETE -> ParishSettingController.DeleteBanner() -> IParishSettingService.DeleteBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishSettingService.DeleteBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The banner identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such banner in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteBanner)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishSetting.DeleteBannerSummary, Description = ParishSwaggerOperationDocs.ParishSetting.DeleteBannerDescription)]
        public async Task<IActionResult> DeleteBanner([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteBannerAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
