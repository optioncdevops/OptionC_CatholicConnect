namespace CatholicConnect.Diocese.API.Controllers.MinistryOverview
{
    /// <summary>
    /// API controller of the "Ministries" page of the Diocese microservice (menu "Ministries" > "Ministries", feature 50): every ministry body of the
    /// signed-in user's diocese in one list. Read only; a body is changed on the page of its kind.
    /// Service Responsibility:
    /// - IMinistryService returns the page; the diocese comes from the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Ministries)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.MinistryOverview.ControllerDescription)]
    public class MinistryOverviewController(IMinistryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of every ministry body of the diocese, all kinds or one.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Ministries" page (server-side paging, search, sort and a kind filter).
        /// Request Flow: Client API GET -> MinistryOverviewController.GetMinistryOverview() -> IMinistryService.GetAllMinistryListAsync() -> Database.
        /// Validation Details: MinistryOverviewQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.GetAllMinistryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryOverviewResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMinistryOverview)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MinistryOverview.GetMinistryOverviewSummary, Description = DioceseSwaggerOperationDocs.MinistryOverview.GetMinistryOverviewDescription)]
        public async Task<IActionResult> GetMinistryOverview([FromQuery] MinistryOverviewQueryDTO query)
        {
            return ApiResultArgs(await service.GetAllMinistryListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
