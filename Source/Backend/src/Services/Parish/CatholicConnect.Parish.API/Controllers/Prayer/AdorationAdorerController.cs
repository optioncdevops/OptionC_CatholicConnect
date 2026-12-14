namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff list of the adorers of an adoration hour of the Parish microservice (Prayer Content, feature 132). The parish is the token's; reading needs the right on Prayer Content.
    /// Service Responsibility:
    /// - IAdorationAdorerService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.AdorationAdorer.ControllerDescription)]
    public class AdorationAdorerController(IAdorationAdorerService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the adorers of an adoration hour of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of the adorers on the Prayer Content tab.
        /// Request Flow: Client API GET -> AdorationAdorerController.GetAdorationAdorers() -> IAdorationAdorerService.GetAdorationAdorersAsync() -> Database.
        /// Validation Details: AdorationAdorerQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationAdorerService.GetAdorationAdorersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAdorationAdorers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.AdorationAdorer.GetAdorationAdorersSummary, Description = ParishSwaggerOperationDocs.AdorationAdorer.GetAdorationAdorersDescription)]
        public async Task<IActionResult> GetAdorationAdorers([FromQuery] AdorationAdorerQueryDTO query)
        {
            return ApiResultArgs(await service.GetAdorationAdorersAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
