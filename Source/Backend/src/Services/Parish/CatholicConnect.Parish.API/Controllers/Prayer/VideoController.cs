namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the video progress of the Parish microservice (Livestream tab of the Prayer page, feature 131). The parish and the user are the token's.
    /// Service Responsibility:
    /// - IVideoService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The video service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Video.ControllerDescription)]
    public class VideoController(IVideoService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Saves the caller's progress on a video.
        /// </summary>
        /// <remarks>
        /// Purpose: Marks a formation video as watched or as continue watching.
        /// Request Flow: Client API POST -> VideoController.SaveVideoProgress() -> IVideoService.SaveProgressAsync() -> Database.
        /// Validation Details: VideoProgressDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVideoService.SaveProgressAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The video and the status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The identifier or the status is invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The video was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveVideoProgress)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Video.SaveVideoProgressSummary, Description = ParishSwaggerOperationDocs.Video.SaveVideoProgressDescription)]
        public async Task<IActionResult> SaveVideoProgress([FromBody] VideoProgressDTO input)
        {
            return ApiResultArgs(await service.SaveProgressAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
