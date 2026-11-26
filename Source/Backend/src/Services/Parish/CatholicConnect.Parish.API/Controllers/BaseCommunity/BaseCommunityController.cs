namespace CatholicConnect.Parish.API.Controllers.BaseCommunity
{
    /// <summary>
    /// API controller for the base communities of the Parish microservice (menu Base Community, feature 44): the list, the form, its families, members and
    /// president choices. The families join a community on the family form (decision P20).
    /// Service Responsibility:
    /// - IBaseCommunityService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    /// <param name="service">The base community service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.BaseCommunities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.BaseCommunity.ControllerDescription)]
    public class BaseCommunityController(IBaseCommunityService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the base communities.
        /// </summary>
        /// <remarks>
        /// Purpose: The Base Community grid (server-side paging, search and sort).
        /// Request Flow: Client API GET -> BaseCommunityController.GetBaseCommunities() -> IBaseCommunityService.GetBaseCommunitiesAsync() -> Database.
        /// Validation Details: BaseCommunityQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.GetBaseCommunitiesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of BaseCommunityListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Base Community.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaseCommunities)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunitiesSummary, Description = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunitiesDescription)]
        public async Task<IActionResult> GetBaseCommunities([FromQuery] BaseCommunityQueryDTO query)
        {
            return ApiResultArgs(await service.GetBaseCommunitiesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> BaseCommunityController.GetBaseCommunity() -> IBaseCommunityService.GetBaseCommunityAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.GetBaseCommunityAsync().
        /// Response Details: Standard ResultArgs holding BaseCommunityResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The community.</returns>
        /// <response code="200">The community.</response>
        /// <response code="403">No right on Base Community.</response>
        /// <response code="404">No such community in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaseCommunity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunitySummary, Description = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityDescription)]
        public async Task<IActionResult> GetBaseCommunity([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetBaseCommunityAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the live families of a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The Families card of the edit form (server-side paging, search and sort).
        /// Request Flow: Client API GET -> BaseCommunityController.GetBaseCommunityFamilies() -> IBaseCommunityService.GetFamiliesAsync() -> Database.
        /// Validation Details: BaseCommunityFamilyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.GetFamiliesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of BaseCommunityFamilyResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Base Community.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaseCommunityFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityFamiliesSummary, Description = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityFamiliesDescription)]
        public async Task<IActionResult> GetBaseCommunityFamilies([FromQuery] BaseCommunityFamilyQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamiliesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the edit form (server-side paging, search and sort).
        /// Request Flow: Client API GET -> BaseCommunityController.GetBaseCommunityMembers() -> IBaseCommunityService.GetMembersAsync() -> Database.
        /// Validation Details: BaseCommunityMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.GetMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of BaseCommunityMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Base Community.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaseCommunityMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityMembersSummary, Description = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityMembersDescription)]
        public async Task<IActionResult> GetBaseCommunityMembers([FromQuery] BaseCommunityMemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the heads of the live families of a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The President select of the edit form.
        /// Request Flow: Client API GET -> BaseCommunityController.GetBaseCommunityPresidents() -> IBaseCommunityService.GetPresidentsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.GetPresidentsAsync().
        /// Response Details: Standard ResultArgs holding a list of PersonSearchResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The heads with their family names.</returns>
        /// <response code="200">The heads.</response>
        /// <response code="403">No right on Base Community.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaseCommunityPresidents)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityPresidentsSummary, Description = ParishSwaggerOperationDocs.BaseCommunity.GetBaseCommunityPresidentsDescription)]
        public async Task<IActionResult> GetBaseCommunityPresidents([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetPresidentsAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> BaseCommunityController.SaveBaseCommunity() -> IBaseCommunityService.AddBaseCommunityAsync() -> Database.
        /// Validation Details: BaseCommunityDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.AddBaseCommunityAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Base Community.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveBaseCommunity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.SaveBaseCommunitySummary, Description = ParishSwaggerOperationDocs.BaseCommunity.SaveBaseCommunityDescription)]
        public async Task<IActionResult> SaveBaseCommunity([FromBody] BaseCommunityDTO input)
        {
            return ApiResultArgs(await service.AddBaseCommunityAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> BaseCommunityController.UpdateBaseCommunity() -> IBaseCommunityService.UpdateBaseCommunityAsync() -> Database.
        /// Validation Details: BaseCommunityUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.UpdateBaseCommunityAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the president.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Base Community.</response>
        /// <response code="404">No such community in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The president is not the head of a family of the community.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateBaseCommunity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.UpdateBaseCommunitySummary, Description = ParishSwaggerOperationDocs.BaseCommunity.UpdateBaseCommunityDescription)]
        public async Task<IActionResult> UpdateBaseCommunity([FromBody] BaseCommunityUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateBaseCommunityAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> BaseCommunityController.DeleteBaseCommunity() -> IBaseCommunityService.DeleteBaseCommunityAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on Base Community.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaseCommunityService.DeleteBaseCommunityAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Base Community.</response>
        /// <response code="404">No such community in the parish.</response>
        /// <response code="409">Families belong to the community.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteBaseCommunity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.BaseCommunity.DeleteBaseCommunitySummary, Description = ParishSwaggerOperationDocs.BaseCommunity.DeleteBaseCommunityDescription)]
        public async Task<IActionResult> DeleteBaseCommunity([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteBaseCommunityAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
