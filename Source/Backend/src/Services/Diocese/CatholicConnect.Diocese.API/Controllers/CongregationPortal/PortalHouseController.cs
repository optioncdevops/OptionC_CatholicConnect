namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the houses of the Congregation portal (Religious Congregations RC6 house picker, RC7 house pages). Every action needs a Congregation token (a staff
    /// token is refused) and an active congregation account, checked fresh by CongregationAccessFilter; the scope comes from the token. A Local Superior reads and updates
    /// the own house; adding and deleting a house is a Provincial's (403 for a Local Superior).
    /// Service Responsibility:
    /// - IPortalHouseService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalHouse.ControllerDescription)]
    public class PortalHouseController(IPortalHouseService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The house picker of the Users page (no presence) and the house / parish selects of the portal forms.
        /// Request Flow: Client API GET -> PortalHouseController.GetHouseOptions() -> IPortalHouseService.GetHouseOptionsAsync() -> Database.
        /// Validation Details: PortalHouseOptionQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.GetHouseOptionsAsync().
        /// Response Details: Standard ResultArgs holding a PortalHouseOptionsResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouseOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.GetHouseOptionsSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.GetHouseOptionsDescription)]
        public async Task<IActionResult> GetHouseOptions([FromQuery] PortalHouseOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseOptionsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the houses in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses page of the portal.
        /// Request Flow: Client API GET -> PortalHouseController.GetHouses() -> IPortalHouseService.GetHouseListAsync() -> Database.
        /// Validation Details: PortalHouseQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.GetHouseListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalHouseListResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouses)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.GetHousesSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.GetHousesDescription)]
        public async Task<IActionResult> GetHouses([FromQuery] PortalHouseQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one house in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the house form of the portal.
        /// Request Flow: Client API GET -> PortalHouseController.GetHouse() -> IPortalHouseService.GetHouseByIdAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.GetHouseByIdAsync().
        /// Response Details: Standard ResultArgs holding a CongregationHouseDetailResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The house.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such house in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouse)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.GetHouseSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.GetHouseDescription)]
        public async Task<IActionResult> GetHouse([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetHouseByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add House form of the portal.
        /// Request Flow: Client API POST -> PortalHouseController.SaveHouse() -> IPortalHouseService.AddHouseAsync() -> Database.
        /// Validation Details: CongregationHouseDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.AddHouseAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">The presence is not in scope.</response>
        /// <response code="409">Another house of the presence has the name.</response>
        /// <response code="422">The parish or the house type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveHouse)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.SaveHouseSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.SaveHouseDescription)]
        public async Task<IActionResult> SaveHouse([FromBody] CongregationHouseDTO input)
        {
            return ApiResultArgs(await service.AddHouseAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit House form of the portal (a Local Superior: the own house).
        /// Request Flow: Client API PUT -> PortalHouseController.UpdateHouse() -> IPortalHouseService.UpdateHouseAsync() -> Database.
        /// Validation Details: CongregationHouseUpdateDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.UpdateHouseAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such house in scope.</response>
        /// <response code="409">Another house of the presence has the name.</response>
        /// <response code="422">The parish or the house type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateHouse)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.UpdateHouseSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.UpdateHouseDescription)]
        public async Task<IActionResult> UpdateHouse([FromBody] CongregationHouseUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateHouseAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Houses page.
        /// Request Flow: Client API DELETE -> PortalHouseController.DeleteHouse() -> IPortalHouseService.DeleteHouseAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.DeleteHouseAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such house in scope.</response>
        /// <response code="409">The house has current residents.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteHouse)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.DeleteHouseSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.DeleteHouseDescription)]
        public async Task<IActionResult> DeleteHouse([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteHouseAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
