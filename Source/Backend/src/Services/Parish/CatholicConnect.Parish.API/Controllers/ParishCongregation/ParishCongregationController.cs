namespace CatholicConnect.Parish.API.Controllers.ParishCongregation
{
    /// <summary>
    /// API controller for the read-only Religious Congregations page of the Parish microservice (menu feature "Religious Congregations", decision RC12): the congregations
    /// related to the signed-in user's parish, the religious serving there, and one congregation's view. Every action only reads and needs a signed-in user with the right on
    /// the feature (Read Only or Read/Write).
    /// Service Responsibility:
    /// - ICongregationParishViewService (DPCommon, shared code of the Diocese and Parish portals) returns ResultArgs; the parish and the diocese are the signed-in user's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.ReligiousCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishCongregation.ParishCongregationControllerDescription)]
    public class ParishCongregationController(ICongregationParishViewService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregations related to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregations tab of the Religious Congregations page.
        /// Request Flow: Client API GET -> ParishCongregationController.GetCongregations() -> ICongregationParishViewService.GetCongregationsAsync() -> Database.
        /// Validation Details: CongregationParishViewQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishViewService.GetCongregationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationParishViewListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCongregations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCongregation.GetCongregationsSummary, Description = ParishSwaggerOperationDocs.ParishCongregation.GetCongregationsDescription)]
        public async Task<IActionResult> GetCongregations([FromQuery] CongregationParishViewQueryDTO query)
        {
            return ApiResultArgs(await service.GetCongregationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the religious currently serving in the signed-in user's parish, its institutions or the works located in it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Religious Serving Here tab of the Religious Congregations page.
        /// Request Flow: Client API GET -> ParishCongregationController.GetReligiousServing() -> ICongregationParishViewService.GetReligiousServingAsync() -> Database.
        /// Validation Details: CongregationParishViewQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishViewService.GetReligiousServingAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationReligiousServingResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetReligiousServing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCongregation.GetReligiousServingSummary, Description = ParishSwaggerOperationDocs.ParishCongregation.GetReligiousServingDescription)]
        public async Task<IActionResult> GetReligiousServing([FromQuery] CongregationParishViewQueryDTO query)
        {
            return ApiResultArgs(await service.GetReligiousServingAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one congregation related to the signed-in user's parish with its houses and works located there.
        /// </summary>
        /// <remarks>
        /// Purpose: The View dialog of the Congregations tab.
        /// Request Flow: Client API GET -> ParishCongregationController.GetCongregation() -> ICongregationParishViewService.GetCongregationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishViewService.GetCongregationAsync().
        /// Response Details: Standard ResultArgs holding a CongregationParishViewDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The view.</returns>
        /// <response code="200">The view.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The congregation is not related to the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCongregation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCongregation.GetCongregationSummary, Description = ParishSwaggerOperationDocs.ParishCongregation.GetCongregationDescription)]
        public async Task<IActionResult> GetCongregation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCongregationAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
