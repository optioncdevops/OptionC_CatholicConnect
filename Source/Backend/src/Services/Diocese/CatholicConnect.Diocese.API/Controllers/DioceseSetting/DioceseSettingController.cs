namespace CatholicConnect.Diocese.API.Controllers.DioceseSetting
{
    /// <summary>
    /// API controller for the General Settings page of the Diocese microservice (menu feature "General Settings"): the id prefixes, the Google Calendar fields,
    /// the diocese logo, the digital signature and the banner images of the signed-in user's diocese. Every action needs a signed-in user with the right on the
    /// feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IDioceseSettingService applies the business rules, stores the image files and returns ResultArgs; the diocese and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.GeneralSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.DioceseSetting.ControllerDescription)]
    public class DioceseSettingController(IDioceseSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings and the banners of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: Client API GET -> DioceseSettingController.GetSetting() -> IDioceseSettingService.GetSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.GetSettingAsync().
        /// Response Details: Standard ResultArgs holding a DioceseSettingDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The settings and banners.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSetting)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.GetSettingSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.GetSettingDescription)]
        public async Task<IActionResult> GetSetting()
        {
            return ApiResultArgs(await service.GetSettingAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one banner of the diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the General Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> DioceseSettingController.GetBanner() -> IDioceseSettingService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The banner identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such banner in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.GetBannerSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.GetBannerDescription)]
        public async Task<IActionResult> GetBanner([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of the diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the General Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> DioceseSettingController.GetLogo() -> IDioceseSettingService.GetLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.GetLogoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The diocese has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetLogo)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.GetLogoSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.GetLogoDescription)]
        public async Task<IActionResult> GetLogo()
        {
            return ApiFileResultArgs(await service.GetLogoAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the digital signature of the diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the digital signature on the General Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> DioceseSettingController.GetSignature() -> IDioceseSettingService.GetSignatureAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.GetSignatureAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The diocese has no digital signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.GetSignatureSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.GetSignatureDescription)]
        public async Task<IActionResult> GetSignature()
        {
            return ApiFileResultArgs(await service.GetSignatureAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the time zone of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Time Zone field of General Settings.
        /// Request Flow: Client API GET -> DioceseSettingController.GetTimeZone() -> IDioceseSettingService.GetTimeZoneAsync().
        /// Validation Details: None.
        /// Business Logic: None; the service reads the diocese of the token.
        /// Service Interaction: Calls IDioceseSettingService.GetTimeZoneAsync().
        /// Response Details: 200 with the zone (null when none is configured), 404 or 500.
        /// </remarks>
        /// <returns>The zone.</returns>
        /// <response code="200">The zone.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetTimeZone)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.GetTimeZoneSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.GetTimeZoneDescription)]
        public async Task<IActionResult> GetTimeZone()
        {
            return ApiResultArgs(await service.GetTimeZoneAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads a banner image of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of the General Settings page.
        /// Request Flow: Client API POST (multipart) -> DioceseSettingController.SaveBanner() -> IDioceseSettingService.AddBannerAsync() -> File folder and Database.
        /// Validation Details: DioceseBannerDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.AddBannerAsync().
        /// Response Details: Standard ResultArgs holding the new banner id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The image file.</param>
        /// <returns>The new banner identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The diocese already has the most banners allowed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.SaveBannerSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.SaveBannerDescription)]
        public async Task<IActionResult> SaveBanner([FromForm] DioceseBannerDTO input)
        {
            return ApiResultArgs(await service.AddBannerAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the General Settings form.
        /// Request Flow: Client API PUT -> DioceseSettingController.SaveSetting() -> IDioceseSettingService.SaveSettingAsync() -> Database.
        /// Validation Details: DioceseSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.SaveSettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveSetting)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.SaveSettingSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.SaveSettingDescription)]
        public async Task<IActionResult> SaveSetting([FromBody] DioceseSettingDTO input)
        {
            return ApiResultArgs(await service.SaveSettingAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the logo of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the General Settings page.
        /// Request Flow: Client API PUT (multipart) -> DioceseSettingController.SaveLogo() -> IDioceseSettingService.SaveLogoAsync() -> File folder and Database.
        /// Validation Details: DioceseLogoDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.SaveLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The image file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveLogo)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.SaveLogoSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.SaveLogoDescription)]
        public async Task<IActionResult> SaveLogo([FromForm] DioceseLogoDTO input)
        {
            return ApiResultArgs(await service.SaveLogoAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the digital signature of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The digital signature upload of the General Settings page.
        /// Request Flow: Client API PUT (multipart) -> DioceseSettingController.SaveSignature() -> IDioceseSettingService.SaveSignatureAsync() -> File folder and Database.
        /// Validation Details: DioceseSignatureDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.SaveSignatureAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The image file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.SaveSignatureSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.SaveSignatureDescription)]
        public async Task<IActionResult> SaveSignature([FromForm] DioceseSignatureDTO input)
        {
            return ApiResultArgs(await service.SaveSignatureAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the time zone of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Time Zone field of General Settings.
        /// Request Flow: Client API PUT -> DioceseSettingController.SaveTimeZone() -> IDioceseSettingService.SaveTimeZoneAsync().
        /// Validation Details: DioceseTimeZoneDTOValidator allows only the seven USA zones.
        /// Business Logic: None here.
        /// Service Interaction: Calls IDioceseSettingService.SaveTimeZoneAsync().
        /// Response Details: 200, 400, 403, 404 or 500.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The zone is not supported.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveTimeZone)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.SaveTimeZoneSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.SaveTimeZoneDescription)]
        public async Task<IActionResult> SaveTimeZone([FromBody] DioceseTimeZoneDTO input)
        {
            return ApiResultArgs(await service.SaveTimeZoneAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner on the General Settings page.
        /// Request Flow: Client API DELETE -> DioceseSettingController.DeleteBanner() -> IDioceseSettingService.DeleteBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.DeleteBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The banner identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such banner in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.DeleteBannerSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.DeleteBannerDescription)]
        public async Task<IActionResult> DeleteBanner([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteBannerAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the logo of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the logo card on the General Settings page.
        /// Request Flow: Client API DELETE -> DioceseSettingController.DeleteLogo() -> IDioceseSettingService.DeleteLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature (the same right as the upload).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.DeleteLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese has no logo, or no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteLogo)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.DeleteLogoSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.DeleteLogoDescription)]
        public async Task<IActionResult> DeleteLogo()
        {
            return ApiResultArgs(await service.DeleteLogoAsync(), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the digital signature of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the digital signature card on the General Settings page.
        /// Request Flow: Client API DELETE -> DioceseSettingController.DeleteSignature() -> IDioceseSettingService.DeleteSignatureAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature (the same right as the upload).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.DeleteSignatureAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese has no digital signature, or no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseSetting.DeleteSignatureSummary, Description = DioceseSwaggerOperationDocs.DioceseSetting.DeleteSignatureDescription)]
        public async Task<IActionResult> DeleteSignature()
        {
            return ApiResultArgs(await service.DeleteSignatureAsync(), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
