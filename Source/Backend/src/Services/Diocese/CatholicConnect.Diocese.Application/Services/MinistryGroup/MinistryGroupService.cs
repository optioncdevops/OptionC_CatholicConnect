namespace CatholicConnect.Diocese.Application.Services.MinistryGroup
{
    /// <summary>
    /// Business-logic implementation of IMinistryGroupService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Groups pages (read only); the person is the signed-in user's, the diocese is the user's; failures are logged.
    /// </summary>
    public class MinistryGroupService(IMinistryGroupRepository repository, UserContextData userContext, ILogger<MinistryGroupService> logger): IMinistryGroupService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the ministries the signed-in user is an active member of.
        /// </summary>
        /// <remarks>
        /// Purpose: The Groups page.
        /// Request Flow: MinistryGroupController.GetMyGroups() -> MinistryGroupService.GetMyGroupsAsync() -> IMinistryGroupRepository.GetMyGroupsAsync().
        /// Validation Details: MinistryGroupQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given; the person is the signed-in user.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetMyGroupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyGroupsAsync(MinistryGroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMyGroupsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetGroupsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the header of one group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The top of the group details page.
        /// Request Flow: MinistryGroupController.GetGroup() -> MinistryGroupService.GetGroupAsync() -> IMinistryGroupRepository.GetGroupAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A group the user is not an active member of, or of another diocese, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMinistryGroupRepository.GetGroupAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The group (ministry) identifier.</param>
        /// <returns>ResultArgs containing the header.</returns>
        public async Task<ResultArgs> GetGroupAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var group = await repository.GetGroupAsync(id);
                    result.StatusCode = group is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = group is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = group;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetGroupFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Members grid.
        /// Request Flow: MinistryGroupController.GetGroupMembers() -> MinistryGroupService.GetMembersAsync() -> IMinistryGroupRepository.GetMembersAsync().
        /// Validation Details: MinistryGroupDetailQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the group, paging, search and sort on as given; empty when the user is not an active member of the group.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMembersAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetGroupFailed, query.MinistryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the activities of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Activities grid.
        /// Request Flow: MinistryGroupController.GetGroupActivities() -> MinistryGroupService.GetActivitiesAsync() -> IMinistryGroupRepository.GetActivitiesAsync().
        /// Validation Details: MinistryGroupDetailQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the group, paging, search and sort on as given; empty when the user is not an active member of the group.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetActivitiesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetActivitiesAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetActivitiesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetGroupFailed, query.MinistryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the meetings of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes of Meeting grid of the group details page.
        /// Request Flow: MinistryGroupController.GetGroupMeetings() -> MinistryGroupService.GetMeetingsAsync() -> IMinistryGroupRepository.GetMeetingsAsync().
        /// Validation Details: MinistryGroupDetailQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the group, paging, search and sort on as given; empty when the user is not an active member of the group.
        /// Repository Interaction: Calls IMinistryGroupRepository.GetMeetingsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMeetingsAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMeetingsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetGroupFailed, query.MinistryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
