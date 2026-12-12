namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the Mass readings of the Parish microservice (Bible readings tab of the Prayer page, feature 131). Every signed-in parish user with the right reads
    /// the readings of today.
    /// Service Responsibility:
    /// - IReadingService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The reading service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Reading.ControllerDescription)]
    public class ReadingController(IReadingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Mass readings of today.
        /// </summary>
        /// <remarks>
        /// Purpose: The readings list and the Gospel card of the Bible readings tab.
        /// Request Flow: Client API GET -> ReadingController.GetTodayReadings() -> IReadingService.GetTodayAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReadingService.GetTodayAsync().
        /// Response Details: Standard ResultArgs holding a TodayReadingsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The date, the USCCB link and the readings.</returns>
        /// <response code="200">The readings of today.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetTodayReadings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Reading.GetTodayReadingsSummary, Description = ParishSwaggerOperationDocs.Reading.GetTodayReadingsDescription)]
        public async Task<IActionResult> GetTodayReadings()
        {
            return ApiResultArgs(await service.GetTodayAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Mass readings of a date with the full text.
        /// </summary>
        /// <remarks>
        /// Purpose: The readings card and the full readings page of the Prayer page.
        /// Request Flow: Client API GET -> ReadingController.GetReadings() -> IReadingService.GetByDateAsync() -> Database.
        /// Validation Details: ReadingQueryDTOValidator checks the date (yyyy-MM-dd or none); FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReadingService.GetByDateAsync().
        /// Response Details: Standard ResultArgs holding a TodayReadingsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date (none means today).</param>
        /// <returns>The day, its title, the USCCB link and the readings with their full text.</returns>
        /// <response code="200">The readings of the date.</response>
        /// <response code="400">The date is not valid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetReadings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Reading.GetReadingsSummary, Description = ParishSwaggerOperationDocs.Reading.GetReadingsDescription)]
        public async Task<IActionResult> GetReadings([FromQuery] ReadingQueryDTO query)
        {
            return ApiResultArgs(await service.GetByDateAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
