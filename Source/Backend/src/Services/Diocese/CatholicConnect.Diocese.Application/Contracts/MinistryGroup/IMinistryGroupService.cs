namespace CatholicConnect.Diocese.Application.Contracts.MinistryGroup
{
    /// <summary>
    /// Service contract for the Groups pages: the ministries the signed-in user is an active member of, and the details of one of them.
    /// Acts as the business-logic layer between MinistryGroupController and IMinistryGroupRepository. The person is always the signed-in user.
    /// </summary>
    public interface IMinistryGroupService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the ministries the signed-in user is an active member of.
        /// </summary>
        /// <remarks>
        /// Purpose: The Groups page.
        /// Request Flow: MinistryGroupController.GetMyGroups() -> IMinistryGroupService.GetMyGroupsAsync() -> IMinistryGroupRepository.GetMyGroupsAsync().
        /// Validation Details: MinistryGroupQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The person is the signed-in user, never a value of the request (the legacy took a user id from the browser).
        /// Repository Interaction: Calls IMinistryGroupRepository.GetMyGroupsAsync().
        /// Response Details: ResultArgs with a PagedResult of MinistryGroupSummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyGroupsAsync(MinistryGroupQueryDTO query);

        /// <summary>
        /// Returns the header of one group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The top of the group details page.
        /// Request Flow: MinistryGroupController.GetGroup() -> IMinistryGroupService.GetGroupAsync() -> IMinistryGroupRepository.GetGroupAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A group the user is not an active member of answers NotFound, as if it did not exist.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetGroupAsync().
        /// Response Details: ResultArgs with a MinistryGroupResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The group (ministry) identifier.</param>
        /// <returns>ResultArgs containing the header.</returns>
        Task<ResultArgs> GetGroupAsync(int id);

        /// <summary>
        /// Returns one page of the members of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Members grid.
        /// Request Flow: MinistryGroupController.GetGroupMembers() -> IMinistryGroupService.GetMembersAsync() -> IMinistryGroupRepository.GetMembersAsync().
        /// Validation Details: MinistryGroupDetailQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Empty when the user is not an active member of the group.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetMembersAsync().
        /// Response Details: ResultArgs with a PagedResult of MinistryGroupMemberResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMembersAsync(MinistryGroupDetailQueryDTO query);

        /// <summary>
        /// Returns one page of the activities of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Activities grid.
        /// Request Flow: MinistryGroupController.GetGroupActivities() -> IMinistryGroupService.GetActivitiesAsync() -> IMinistryGroupRepository.GetActivitiesAsync().
        /// Validation Details: MinistryGroupDetailQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Empty when the user is not an active member of the group.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetActivitiesAsync().
        /// Response Details: ResultArgs with a PagedResult of ActivitySummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetActivitiesAsync(MinistryGroupDetailQueryDTO query);

        /// <summary>
        /// Returns one page of the meetings of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes of Meeting grid of the group details page.
        /// Request Flow: MinistryGroupController.GetGroupMeetings() -> IMinistryGroupService.GetMeetingsAsync() -> IMinistryGroupRepository.GetMeetingsAsync().
        /// Validation Details: MinistryGroupDetailQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Empty when the user is not an active member of the group.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetMeetingsAsync().
        /// Response Details: ResultArgs with a PagedResult of MinistryGroupMeetingResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMeetingsAsync(MinistryGroupDetailQueryDTO query);

        #endregion GET Methods
    }
}
