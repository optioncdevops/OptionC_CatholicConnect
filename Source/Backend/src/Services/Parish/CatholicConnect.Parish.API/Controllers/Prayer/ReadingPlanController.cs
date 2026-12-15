namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the member reading plan of the Parish microservice (Bible readings tab of the Prayer page, feature 131). Every signed-in parish user with the right
    /// reads the plan that runs today and marks passages read; the parish and the user are the token's.
    /// Service Responsibility:
    /// - IReadingPlanService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The reading plan service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ReadingPlan.ControllerDescription)]
    public class ReadingPlanController(IReadingPlanService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every reading plan that runs today with the caller's progress.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading plan card of the Bible readings tab.
        /// Request Flow: Client API GET -> ReadingPlanController.GetReadingPlan() -> IReadingPlanService.GetPlanAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReadingPlanService.GetPlanAsync().
        /// Response Details: Standard ResultArgs holding a list of ReadingPlanResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The plans with their passages.</returns>
        /// <response code="200">The plans.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetReadingPlan)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ReadingPlan.GetReadingPlanSummary, Description = ParishSwaggerOperationDocs.ReadingPlan.GetReadingPlanDescription)]
        public async Task<IActionResult> GetReadingPlan()
        {
            return ApiResultArgs(await service.GetPlanAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Marks a passage of the reading plan read, or takes the mark away again.
        /// </summary>
        /// <remarks>
        /// Purpose: The checkbox of a passage.
        /// Request Flow: Client API POST -> ReadingPlanController.CheckPlanItem() -> IReadingPlanService.CheckItemAsync() -> Database.
        /// Validation Details: ReadingPlanItemDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReadingPlanService.CheckItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The plan and the position.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The passage was marked read or unread.</response>
        /// <response code="400">The body values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The plan or the passage is not available.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CheckPlanItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ReadingPlan.CheckPlanItemSummary, Description = ParishSwaggerOperationDocs.ReadingPlan.CheckPlanItemDescription)]
        public async Task<IActionResult> CheckPlanItem([FromBody] ReadingPlanItemDTO input)
        {
            return ApiResultArgs(await service.CheckItemAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
