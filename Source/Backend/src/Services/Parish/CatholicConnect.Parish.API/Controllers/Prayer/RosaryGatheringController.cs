namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the rosary gatherings of the Rosary tab of the Parish microservice (feature 131). Every signed-in parish user with the right reads the gatherings of the caller's parish.
    /// Service Responsibility:
    /// - IRosaryGatheringService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The rosary gathering service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.RosaryGathering.ControllerDescription)]
    public class RosaryGatheringController(IRosaryGatheringService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the rosary gatherings of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pray With The Parish card of the Rosary tab.
        /// Request Flow: Client API GET -> RosaryGatheringController.GetRosaryGatherings() -> IRosaryGatheringService.GetRosaryGatheringsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRosaryGatheringService.GetRosaryGatheringsAsync().
        /// Response Details: Standard ResultArgs holding a list with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The gatherings.</returns>
        /// <response code="200">The gatherings.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRosaryGatherings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.RosaryGathering.GetRosaryGatheringsSummary, Description = ParishSwaggerOperationDocs.RosaryGathering.GetRosaryGatheringsDescription)]
        public async Task<IActionResult> GetRosaryGatherings()
        {
            return ApiResultArgs(await service.GetRosaryGatheringsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
