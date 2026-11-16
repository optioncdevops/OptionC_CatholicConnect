namespace CatholicConnect.Diocese.API.Controllers.MinistryGroup
{
    /// <summary>
    /// API controller for the Groups pages of the signed-in user in the Diocese microservice (menu feature "Groups"): the ministries the user is an active member of and the details of each.
    /// Service Responsibility:
    /// - IMinistryGroupService reads for the signed-in user only (the person is never part of a request) and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Groups)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.MinistryGroup.ControllerDescription)]
    public class MinistryGroupController(IMinistryGroupService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the ministries the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Groups page.
        /// Request Flow: Client API GET -> MinistryGroupController.GetMyGroups() -> IMinistryGroupService.GetMyGroupsAsync() -> Database.
        /// Validation Details: MinistryGroupQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the person is the signed-in user.
        /// Service Interaction: Calls IMinistryGroupService.GetMyGroupsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryGroupSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMyGroups)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MinistryGroup.GetMyGroupsSummary, Description = DioceseSwaggerOperationDocs.MinistryGroup.GetMyGroupsDescription)]
        public async Task<IActionResult> GetMyGroups([FromQuery] MinistryGroupQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyGroupsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the header of one group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The top of the group details page.
        /// Request Flow: Client API GET -> MinistryGroupController.GetGroup() -> IMinistryGroupService.GetGroupAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; a group the user does not belong to answers as if it did not exist.
        /// Service Interaction: Calls IMinistryGroupService.GetGroupAsync().
        /// Response Details: Standard ResultArgs holding a MinistryGroupResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The group (ministry) identifier.</param>
        /// <returns>The header.</returns>
        /// <response code="200">The header.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such group, or the user is not an active member of it.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetGroup)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupSummary, Description = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupDescription)]
        public async Task<IActionResult> GetGroup([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetGroupAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Members grid.
        /// Request Flow: Client API GET -> MinistryGroupController.GetGroupMembers() -> IMinistryGroupService.GetMembersAsync() -> Database.
        /// Validation Details: MinistryGroupDetailQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; empty when the user is not an active member of the group.
        /// Service Interaction: Calls IMinistryGroupService.GetMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryGroupMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetGroupMembers)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupMembersSummary, Description = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupMembersDescription)]
        public async Task<IActionResult> GetGroupMembers([FromQuery] MinistryGroupDetailQueryDTO query)
        {
            return ApiResultArgs(await service.GetMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the activities of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Activities grid.
        /// Request Flow: Client API GET -> MinistryGroupController.GetGroupActivities() -> IMinistryGroupService.GetActivitiesAsync() -> Database.
        /// Validation Details: MinistryGroupDetailQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; empty when the user is not an active member of the group.
        /// Service Interaction: Calls IMinistryGroupService.GetActivitiesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ActivitySummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetGroupActivities)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupActivitiesSummary, Description = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupActivitiesDescription)]
        public async Task<IActionResult> GetGroupActivities([FromQuery] MinistryGroupDetailQueryDTO query)
        {
            return ApiResultArgs(await service.GetActivitiesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the meetings of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes of Meeting grid of the group details page.
        /// Request Flow: Client API GET -> MinistryGroupController.GetGroupMeetings() -> IMinistryGroupService.GetMeetingsAsync() -> Database.
        /// Validation Details: MinistryGroupDetailQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; empty when the user is not an active member of the group.
        /// Service Interaction: Calls IMinistryGroupService.GetMeetingsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryGroupMeetingResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetGroupMeetings)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupMeetingsSummary, Description = DioceseSwaggerOperationDocs.MinistryGroup.GetGroupMeetingsDescription)]
        public async Task<IActionResult> GetGroupMeetings([FromQuery] MinistryGroupDetailQueryDTO query)
        {
            return ApiResultArgs(await service.GetMeetingsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
