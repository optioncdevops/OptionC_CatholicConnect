namespace CatholicConnect.Diocese.API.Controllers.Community
{
    /// <summary>
    /// API controller for the communities of the signed-in user's diocese in the Diocese microservice (menu feature "Communities").
    /// Service Responsibility:
    /// - IMinistryService applies the business rules for the kind Community and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Communities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Community.ControllerDescription)]
    public class CommunityController(IMinistryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's communities.
        /// </summary>
        /// <remarks>
        /// Purpose: The community list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> CommunityController.GetCommunities() -> IMinistryService.GetMinistryListAsync() -> Database.
        /// Validation Details: MinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Community.
        /// Service Interaction: Calls IMinistryService.GetMinistryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistrySummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCommunities)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Community.GetCommunitiesSummary, Description = DioceseSwaggerOperationDocs.Community.GetCommunitiesDescription)]
        public async Task<IActionResult> GetCommunities([FromQuery] MinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryListAsync(MinistryKind.Community, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one community of the diocese with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the community edit form.
        /// Request Flow: Client API GET -> CommunityController.GetCommunity() -> IMinistryService.GetMinistryByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Community.
        /// Service Interaction: Calls IMinistryService.GetMinistryByIdAsync().
        /// Response Details: Standard ResultArgs holding a MinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The community and its members.</returns>
        /// <response code="200">The community.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such community in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCommunity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Community.GetCommunitySummary, Description = DioceseSwaggerOperationDocs.Community.GetCommunityDescription)]
        public async Task<IActionResult> GetCommunity([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMinistryByIdAsync(MinistryKind.Community, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the community member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the office-bearer role list and search the people a member may be chosen from.
        /// Request Flow: Client API GET -> CommunityController.GetCommunityOptions() -> IMinistryService.GetMinistryOptionsAsync() -> Database.
        /// Validation Details: MinistryPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Community.
        /// Service Interaction: Calls IMinistryService.GetMinistryOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MinistryOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search prefix and the number of rows.</param>
        /// <returns>The roles and the people.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCommunityOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Community.GetCommunityOptionsSummary, Description = DioceseSwaggerOperationDocs.Community.GetCommunityOptionsDescription)]
        public async Task<IActionResult> GetCommunityOptions([FromQuery] MinistryPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryOptionsAsync(MinistryKind.Community, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a community to the diocese with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> CommunityController.SaveCommunity() -> IMinistryService.AddMinistryAsync() -> Database.
        /// Validation Details: MinistryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Community.
        /// Service Interaction: Calls IMinistryService.AddMinistryAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new community and its members.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The community was added.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveCommunity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Community.SaveCommunitySummary, Description = DioceseSwaggerOperationDocs.Community.SaveCommunityDescription)]
        public async Task<IActionResult> SaveCommunity([FromBody] MinistryDTO input)
        {
            return ApiResultArgs(await service.AddMinistryAsync(MinistryKind.Community, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a community of the diocese and its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> CommunityController.UpdateCommunity() -> IMinistryService.UpdateMinistryAsync() -> Database.
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Community.
        /// Service Interaction: Calls IMinistryService.UpdateMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier, the new values and the member list.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The community was updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such community in the diocese.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCommunity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Community.UpdateCommunitySummary, Description = DioceseSwaggerOperationDocs.Community.UpdateCommunityDescription)]
        public async Task<IActionResult> UpdateCommunity([FromBody] MinistryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMinistryAsync(MinistryKind.Community, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a community of the diocese and its members (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> CommunityController.DeleteCommunity() -> IMinistryService.DeleteMinistryAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Community.
        /// Service Interaction: Calls IMinistryService.DeleteMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The community was deleted.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such community in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCommunity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Community.DeleteCommunitySummary, Description = DioceseSwaggerOperationDocs.Community.DeleteCommunityDescription)]
        public async Task<IActionResult> DeleteCommunity([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMinistryAsync(MinistryKind.Community, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
