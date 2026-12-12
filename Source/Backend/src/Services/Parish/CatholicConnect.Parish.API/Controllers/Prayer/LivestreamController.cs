namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the Livestream tab of the Parish microservice (Prayer page, feature 131). Every signed-in parish user with the right reads the featured broadcast,
    /// the upcoming ones, the recorded homilies and the formation videos.
    /// Service Responsibility:
    /// - ILivestreamService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The livestream service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Livestream.ControllerDescription)]
    public class LivestreamController(ILivestreamService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Livestream tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The livestream card, the upcoming broadcasts, the homilies and the formation videos.
        /// Request Flow: Client API GET -> LivestreamController.GetLivestream() -> ILivestreamService.GetLivestreamAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamService.GetLivestreamAsync().
        /// Response Details: Standard ResultArgs holding a LivestreamResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The Livestream tab.</returns>
        /// <response code="200">The Livestream tab.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLivestream)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Livestream.GetLivestreamSummary, Description = ParishSwaggerOperationDocs.Livestream.GetLivestreamDescription)]
        public async Task<IActionResult> GetLivestream()
        {
            return ApiResultArgs(await service.GetLivestreamAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
