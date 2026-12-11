namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the going-live notice setting of a member of the Parish microservice (feature 131). The parish and the user are the token's, so a member only changes their own setting.
    /// Service Responsibility:
    /// - ILivestreamReminderService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The going-live notice service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.LivestreamReminder.ControllerDescription)]
    public class LivestreamReminderController(ILivestreamReminderService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns whether the caller asked for the going-live notice.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notify Me switch of the Parish Livestream card.
        /// Request Flow: Client API GET -> LivestreamReminderController.GetLivestreamReminder() -> ILivestreamReminderService.GetLivestreamReminderAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamReminderService.GetLivestreamReminderAsync().
        /// Response Details: Standard ResultArgs holding a LivestreamReminderResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The setting.</returns>
        /// <response code="200">The setting.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLivestreamReminder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LivestreamReminder.GetLivestreamReminderSummary, Description = ParishSwaggerOperationDocs.LivestreamReminder.GetLivestreamReminderDescription)]
        public async Task<IActionResult> GetLivestreamReminder()
        {
            return ApiResultArgs(await service.GetLivestreamReminderAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Turns the going-live notice on or off for the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notify Me switch of the Parish Livestream card.
        /// Request Flow: Client API POST -> LivestreamReminderController.SaveLivestreamReminder() -> ILivestreamReminderService.SaveLivestreamReminderAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamReminderService.SaveLivestreamReminderAsync().
        /// Response Details: Standard ResultArgs holding a LivestreamReminderResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="input">The choice.</param>
        /// <returns>The saved setting.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="403">No Read/Write right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveLivestreamReminder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LivestreamReminder.SaveLivestreamReminderSummary, Description = ParishSwaggerOperationDocs.LivestreamReminder.SaveLivestreamReminderDescription)]
        public async Task<IActionResult> SaveLivestreamReminder([FromBody] LivestreamReminderDTO input)
        {
            return ApiResultArgs(await service.SaveLivestreamReminderAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
