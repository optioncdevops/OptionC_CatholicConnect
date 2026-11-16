namespace CatholicConnect.Diocese.Infrastructure.Interfaces.MinistryGroup
{
    /// <summary>
    /// Repository interface for the Groups pages of the Diocese microservice ("my ministries" and the details of one).
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_MinistryGroup_Manage reads used by MinistryGroupService; the diocese and the person are the signed-in user's, from UserContextData.
    /// </summary>
    public interface IMinistryGroupRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the ministries the signed-in user is an active member of.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Groups page.
        /// Request Flow: IMinistryGroupService.GetMyGroupsAsync() -> IMinistryGroupRepository.GetMyGroupsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CallerId, so only the caller's own memberships are read.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.One (my groups) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryGroupSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryGroupSummaryResult>> GetMyGroupsAsync(MinistryGroupQueryDTO query);

        /// <summary>
        /// Reads the header of one group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the group details page.
        /// Request Flow: IMinistryGroupService.GetGroupAsync() -> IMinistryGroupRepository.GetGroupAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A group the caller is not an active member of answers as if it did not exist.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Two (header) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The header, or null.
        /// </remarks>
        /// <param name="ministryId">The group (ministry) identifier.</param>
        /// <returns>The header or null.</returns>
        Task<MinistryGroupResult?> GetGroupAsync(int ministryId);

        /// <summary>
        /// Reads one page of the members of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Group Members grid.
        /// Request Flow: IMinistryGroupService.GetMembersAsync() -> IMinistryGroupRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Empty when the caller is not an active member of the group.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Three (members) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryGroupMemberResult.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryGroupMemberResult>> GetMembersAsync(MinistryGroupDetailQueryDTO query);

        /// <summary>
        /// Reads one page of the activities of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Group Activities grid.
        /// Request Flow: IMinistryGroupService.GetActivitiesAsync() -> IMinistryGroupRepository.GetActivitiesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Empty when the caller is not an active member of the group.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Four (activities) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ActivitySummaryResult.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ActivitySummaryResult>> GetActivitiesAsync(MinistryGroupDetailQueryDTO query);

        /// <summary>
        /// Reads one page of the meetings of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Minutes of Meeting grid.
        /// Request Flow: IMinistryGroupService.GetMeetingsAsync() -> IMinistryGroupRepository.GetMeetingsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Empty when the caller is not an active member of the group.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Five (minutes) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryGroupMeetingResult.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryGroupMeetingResult>> GetMeetingsAsync(MinistryGroupDetailQueryDTO query);

        #endregion GET Methods
    }
}
