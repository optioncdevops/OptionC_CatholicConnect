namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the Rosary guide of the Parish microservice (Rosary tab of the Prayer page, feature 131). Every signed-in parish user with the right reads the
    /// church-wide mysteries and prayers.
    /// Service Responsibility:
    /// - IRosaryService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The Rosary service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Rosary.ControllerDescription)]
    public class RosaryController(IRosaryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the mysteries and the prayers of the Rosary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Rosary tab with the bead-by-bead guide and the mysteries of the four sets.
        /// Request Flow: Client API GET -> RosaryController.GetRosary() -> IRosaryService.GetRosaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRosaryService.GetRosaryAsync().
        /// Response Details: Standard ResultArgs holding a RosaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The mysteries and the prayers.</returns>
        /// <response code="200">The mysteries and the prayers.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRosary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rosary.GetRosarySummary, Description = ParishSwaggerOperationDocs.Rosary.GetRosaryDescription)]
        public async Task<IActionResult> GetRosary()
        {
            return ApiResultArgs(await service.GetRosaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
