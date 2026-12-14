namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff list of the members of a novena of the Parish microservice (Prayer Content, feature 132). The parish is the token's; reading needs the right on Prayer Content.
    /// Service Responsibility:
    /// - INovenaMemberService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.NovenaMember.ControllerDescription)]
    public class NovenaMemberController(INovenaMemberService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of a novena of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of the members on the Prayer Content tab.
        /// Request Flow: Client API GET -> NovenaMemberController.GetNovenaMembers() -> INovenaMemberService.GetNovenaMembersAsync() -> Database.
        /// Validation Details: NovenaMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INovenaMemberService.GetNovenaMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNovenaMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.NovenaMember.GetNovenaMembersSummary, Description = ParishSwaggerOperationDocs.NovenaMember.GetNovenaMembersDescription)]
        public async Task<IActionResult> GetNovenaMembers([FromQuery] NovenaMemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetNovenaMembersAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
