namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the member side of the prayer wall of the Parish microservice (menu "Prayer Wall", feature 131). Every signed-in parish user with the
    /// right reads the wall, says "I prayed", sends a prayer request and sees and closes only the own requests; the staff side is PrayerRequestController.
    /// Service Responsibility:
    /// - IPrayerWallService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    /// <param name="service">The prayer wall service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.PrayerWall.ControllerDescription)]
    public class PrayerWallController(IPrayerWallService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the intentions on the prayer wall.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer wall cards with the category filter.
        /// Request Flow: Client API GET -> PrayerWallController.GetPrayerWall() -> IPrayerWallService.GetWallAsync() -> Database.
        /// Validation Details: PrayerWallQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.GetWallAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PrayerWallItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and the category filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrayerWall)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.GetPrayerWallSummary, Description = ParishSwaggerOperationDocs.PrayerWall.GetPrayerWallDescription)]
        public async Task<IActionResult> GetPrayerWall([FromQuery] PrayerWallQueryDTO query)
        {
            return ApiResultArgs(await service.GetWallAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the figures above the prayer wall.
        /// </summary>
        /// <remarks>
        /// Purpose: The "intentions and prayers offered" line.
        /// Request Flow: Client API GET -> PrayerWallController.GetPrayerWallSummary() -> IPrayerWallService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a PrayerWallSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrayerWallSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.GetPrayerWallSummarySummary, Description = ParishSwaggerOperationDocs.PrayerWall.GetPrayerWallSummaryDescription)]
        public async Task<IActionResult> GetPrayerWallSummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the caller's own prayer requests.
        /// </summary>
        /// <remarks>
        /// Purpose: The "My prayer requests" list.
        /// Request Flow: Client API GET -> PrayerWallController.GetMyPrayerRequests() -> IPrayerWallService.GetMineAsync() -> Database.
        /// Validation Details: PrayerMineQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.GetMineAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MyPrayerRequestResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyPrayerRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.GetMyPrayerRequestsSummary, Description = ParishSwaggerOperationDocs.PrayerWall.GetMyPrayerRequestsDescription)]
        public async Task<IActionResult> GetMyPrayerRequests([FromQuery] PrayerMineQueryDTO query)
        {
            return ApiResultArgs(await service.GetMineAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records that the caller prayed for an intention on the wall, or withdraws the earlier prayer (a toggle).
        /// </summary>
        /// <remarks>
        /// Purpose: The "I prayed" button, a toggle: the first press records the prayer, the next withdraws it.
        /// Request Flow: Client API POST -> PrayerWallController.PrayForRequest() -> IPrayerWallService.PrayAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.PrayAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The prayer was recorded, or the earlier prayer was withdrawn.</response>
        /// <response code="403">No Read/Write right on Prayer Wall.</response>
        /// <response code="404">The intention is not on the wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.PrayForRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.PrayForRequestSummary, Description = ParishSwaggerOperationDocs.PrayerWall.PrayForRequestDescription)]
        public async Task<IActionResult> PrayForRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.PrayAsync(id), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves a prayer request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Submit prayer request" form.
        /// Request Flow: Client API POST (JSON) -> PrayerWallController.SavePrayerRequest() -> IPrayerWallService.AddAsync() -> Database.
        /// Validation Details: PrayerWallRequestDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePrayerRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.SavePrayerRequestSummary, Description = ParishSwaggerOperationDocs.PrayerWall.SavePrayerRequestDescription)]
        public async Task<IActionResult> SavePrayerRequest([FromBody] PrayerWallRequestDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Closes an active prayer request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The close action of "My prayer requests".
        /// Request Flow: Client API PUT -> PrayerWallController.CloseMyPrayerRequest() -> IPrayerWallService.CloseAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.CloseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Closed.</response>
        /// <response code="403">No Read/Write right on Prayer Wall.</response>
        /// <response code="404">No such active request of the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.CloseMyPrayerRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.CloseMyPrayerRequestSummary, Description = ParishSwaggerOperationDocs.PrayerWall.CloseMyPrayerRequestDescription)]
        public async Task<IActionResult> CloseMyPrayerRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.CloseAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a prayer request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the member who created the request.
        /// Request Flow: Client API DELETE -> PrayerWallController.DeleteMyPrayerRequest() -> IPrayerWallService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerWallService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Wall.</response>
        /// <response code="404">No such request of the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMyPrayerRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerWall.DeleteMyPrayerRequestSummary, Description = ParishSwaggerOperationDocs.PrayerWall.DeleteMyPrayerRequestDescription)]
        public async Task<IActionResult> DeleteMyPrayerRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
