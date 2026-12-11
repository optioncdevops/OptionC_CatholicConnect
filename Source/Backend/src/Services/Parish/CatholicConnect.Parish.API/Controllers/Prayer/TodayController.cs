namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the Today tab of the Parish microservice (Prayer page, feature 131). Every signed-in parish user with the right reads the liturgical day, the candles,
    /// the novena in progress and the prayer of the day.
    /// Service Responsibility:
    /// - ITodayService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The Today service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Today.ControllerDescription)]
    public class TodayController(ITodayService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Today tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The hero card, the tiles and the prayer of the day of the Today tab.
        /// Request Flow: Client API GET -> TodayController.GetToday() -> ITodayService.GetTodayAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITodayService.GetTodayAsync().
        /// Response Details: Standard ResultArgs holding a TodayResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The Today tab.</returns>
        /// <response code="200">The Today tab.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetToday)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Today.GetTodaySummary, Description = ParishSwaggerOperationDocs.Today.GetTodayDescription)]
        public async Task<IActionResult> GetToday()
        {
            return ApiResultArgs(await service.GetTodayAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
