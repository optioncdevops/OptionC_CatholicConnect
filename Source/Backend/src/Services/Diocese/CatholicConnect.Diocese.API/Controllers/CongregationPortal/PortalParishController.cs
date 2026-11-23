namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the parish links of the Congregation portal (Religious Congregations RC7, decisions RC14 and RC19), a Provincial's only (403 for a Local Superior). The
    /// diocese owns the links; the portal lists them and proposes a new one, Pending until the diocese approves it. Every action needs a Congregation token and an active
    /// Provincial, checked fresh by CongregationAccessFilter; the scope comes from the token.
    /// Service Responsibility:
    /// - IPortalParishService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess(CongregationPortalRole.Provincial)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalParish.ControllerDescription)]
    public class PortalParishController(IPortalParishService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish links in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parishes page of the portal.
        /// Request Flow: Client API GET -> PortalParishController.GetParishes() -> IPortalParishService.GetParishListAsync() -> Database.
        /// Validation Details: PortalParishQueryDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalParishService.GetParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalParishResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalParish.GetParishesSummary, Description = DioceseSwaggerOperationDocs.PortalParish.GetParishesDescription)]
        public async Task<IActionResult> GetParishes([FromQuery] PortalParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Propose Parish dialog.
        /// Request Flow: Client API POST -> PortalParishController.ProposeParish() -> IPortalParishService.ProposeParishAsync() -> Database.
        /// Validation Details: PortalParishProposeDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalParishService.ProposeParishAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Proposed (Pending).</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">The presence is not in scope.</response>
        /// <response code="409">The presence already has an open link to the parish, or the parish is already entrusted.</response>
        /// <response code="422">The parish is not of the diocese, or Entrusted on a women's congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ProposeParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalParish.ProposeParishSummary, Description = DioceseSwaggerOperationDocs.PortalParish.ProposeParishDescription)]
        public async Task<IActionResult> ProposeParish([FromBody] PortalParishProposeDTO input)
        {
            return ApiResultArgs(await service.ProposeParishAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
