namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff Go Live action of a livestream event of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; the action needs Read/Write.
    /// Service Responsibility:
    /// - ILivestreamGoLiveService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The Go Live service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.LivestreamGoLive.ControllerDescription)]
    public class LivestreamGoLiveController(ILivestreamGoLiveService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Tells the members who asked for it that a livestream event is live.
        /// </summary>
        /// <remarks>
        /// Purpose: The Go Live button of the livestream events list.
        /// Request Flow: Client API POST -> LivestreamGoLiveController.GoLiveLivestream() -> ILivestreamGoLiveService.GoLiveLivestreamAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamGoLiveService.GoLiveLivestreamAsync().
        /// Response Details: Standard ResultArgs with status 200 (the number notified), or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Members were notified.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The event was not found.</response>
        /// <response code="409">The event was already announced.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.GoLiveLivestream)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LivestreamGoLive.GoLiveLivestreamSummary, Description = ParishSwaggerOperationDocs.LivestreamGoLive.GoLiveLivestreamDescription)]
        public async Task<IActionResult> GoLiveLivestream([FromQuery] int id)
        {
            return ApiResultArgs(await service.GoLiveLivestreamAsync(id), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
