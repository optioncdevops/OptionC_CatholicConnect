namespace CatholicConnect.Diocese.API.Controllers.DioceseBranding
{
    /// <summary>
    /// API controller for the branding of the signed-in user's diocese in the Diocese microservice: the logo and the banner images uploaded on the General
    /// Settings page, read by every page of the portal (the header, the report prints, the dashboard banners). Read-only: it needs a signed-in user but no menu
    /// right, because every user of the diocese sees the header and the dashboard; the uploads stay on DioceseSettingController behind the General Settings right.
    /// Service Responsibility:
    /// - IDioceseSettingService reads the rows and files and returns ResultArgs; the diocese is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.DioceseBranding.ControllerDescription)]
    public class DioceseBrandingController(IDioceseSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the logo and the banner list of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the diocese logo in the header and on the report prints, and list the dashboard banners.
        /// Request Flow: Client API GET -> DioceseBrandingController.GetBranding() -> IDioceseSettingService.GetBrandingAsync() -> Database and file folder.
        /// Validation Details: A valid token; no menu right is needed.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseSettingService.GetBrandingAsync().
        /// Response Details: Standard ResultArgs holding a DioceseBrandingResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <returns>The logo and the banners.</returns>
        /// <response code="200">The branding.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetBranding)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseBranding.GetBrandingSummary, Description = DioceseSwaggerOperationDocs.DioceseBranding.GetBrandingDescription)]
        public async Task<IActionResult> GetBranding()
        {
            return ApiResultArgs(await service.GetBrandingAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one banner of the signed-in user's diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the dashboard; the browser never receives a file path.
        /// Request Flow: Client API GET -> DioceseBrandingController.GetBanner() -> IDioceseSettingService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: A valid token; no menu right is needed.
        /// Business Logic: None at the controller level; delegates to the service layer (a banner of another diocese answers 404).
        /// Service Interaction: Calls IDioceseSettingService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 404, 500.
        /// </remarks>
        /// <param name="id">The banner identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="404">No such banner in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseBranding.GetBannerSummary, Description = DioceseSwaggerOperationDocs.DioceseBranding.GetBannerDescription)]
        public async Task<IActionResult> GetBanner([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
