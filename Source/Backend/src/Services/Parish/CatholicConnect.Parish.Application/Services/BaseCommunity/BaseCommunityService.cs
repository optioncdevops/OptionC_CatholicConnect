namespace CatholicConnect.Parish.Application.Services.BaseCommunity
{
    /// <summary>
    /// Business-logic implementation of IBaseCommunityService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the base communities, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish and the user are the token's (the legacy took the parish from the browser and checked only dbo.UserDetails.BEC before a delete).
    /// </summary>
    public class BaseCommunityService(IBaseCommunityRepository repository, UserContextData userContext, ILogger<BaseCommunityService> logger): IBaseCommunityService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the base communities.
        /// </summary>
        /// <remarks>
        /// Purpose: The Base Community grid.
        /// Request Flow: BaseCommunityController.GetBaseCommunities() -> BaseCommunityService.GetBaseCommunitiesAsync() -> IBaseCommunityRepository.GetListAsync().
        /// Validation Details: BaseCommunityQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IBaseCommunityRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetBaseCommunitiesAsync(BaseCommunityQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaseCommunitiesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: BaseCommunityController.GetBaseCommunity() -> BaseCommunityService.GetBaseCommunityAsync() -> IBaseCommunityRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A community of another parish is not found.
        /// Repository Interaction: Calls IBaseCommunityRepository.GetByIdAsync().
        /// Response Details: Success with the community; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>ResultArgs containing the community.</returns>
        public async Task<ResultArgs> GetBaseCommunityAsync(int id)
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
                    var community = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = community;
                    (result.StatusCode, result.StatusMessage) = community is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaseCommunitiesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the live families of a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The Families card of the edit form (legacy "Base Community Families List"), bound on the server.
        /// Request Flow: BaseCommunityController.GetBaseCommunityFamilies() -> BaseCommunityService.GetFamiliesAsync() -> IBaseCommunityRepository.GetFamiliesAsync().
        /// Validation Details: BaseCommunityFamilyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A community of another parish has no families.
        /// Repository Interaction: Calls IBaseCommunityRepository.GetFamiliesAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetFamiliesAsync(BaseCommunityFamilyQueryDTO query)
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
                    result.ResultData = await repository.GetFamiliesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaseCommunityPeopleFailed, query.BaseCommunityId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members of a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the edit form (legacy "Base Community Members List"), bound on the server.
        /// Request Flow: BaseCommunityController.GetBaseCommunityMembers() -> BaseCommunityService.GetMembersAsync() -> IBaseCommunityRepository.GetMembersAsync().
        /// Validation Details: BaseCommunityMemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A community of another parish has no members.
        /// Repository Interaction: Calls IBaseCommunityRepository.GetMembersAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMembersAsync(BaseCommunityMemberQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaseCommunityPeopleFailed, query.BaseCommunityId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the heads of the live families of a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The President select of the edit form (the legacy lookup of the family heads of the community).
        /// Request Flow: BaseCommunityController.GetBaseCommunityPresidents() -> BaseCommunityService.GetPresidentsAsync() -> IBaseCommunityRepository.GetPresidentsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A community of another parish has no heads.
        /// Repository Interaction: Calls IBaseCommunityRepository.GetPresidentsAsync().
        /// Response Details: Success with the heads; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>ResultArgs containing the heads.</returns>
        public async Task<ResultArgs> GetPresidentsAsync(int id)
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
                    result.ResultData = await repository.GetPresidentsAsync(id);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaseCommunityPeopleFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: BaseCommunityController.SaveBaseCommunity() -> BaseCommunityService.AddBaseCommunityAsync() -> IBaseCommunityRepository.AddAsync().
        /// Validation Details: BaseCommunityDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IBaseCommunityRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddBaseCommunityAsync(BaseCommunityDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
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
                    var saved = await repository.AddAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((BaseCommunitySaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveBaseCommunityFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: BaseCommunityController.UpdateBaseCommunity() -> BaseCommunityService.UpdateBaseCommunityAsync() -> IBaseCommunityRepository.UpdateAsync().
        /// Validation Details: BaseCommunityUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); the president must be the head of a live family of the community.
        /// Repository Interaction: Calls IBaseCommunityRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier and the president.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateBaseCommunityAsync(BaseCommunityUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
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
                    var saved = await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (BaseCommunitySaveStatus)saved.Result == BaseCommunitySaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((BaseCommunitySaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveBaseCommunityFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a base community.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: BaseCommunityController.DeleteBaseCommunity() -> BaseCommunityService.DeleteBaseCommunityAsync() -> IBaseCommunityRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); refused while live families belong to it (the legacy let families point at a deleted one).
        /// Repository Interaction: Calls IBaseCommunityRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteBaseCommunityAsync(int id)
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
                    var status = id > 0 ? (BaseCommunitySaveStatus)(await repository.DeleteAsync(id)).Result : BaseCommunitySaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == BaseCommunitySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteBaseCommunityFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_BaseCommunity_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(BaseCommunitySaveStatus status)
        {
            return status switch
            {
                BaseCommunitySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                BaseCommunitySaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.BaseCommunityNameExists),
                BaseCommunitySaveStatus.HasFamilies => (ErrorCodes.Conflict, ParishMessages.BaseCommunityHasFamilies),
                BaseCommunitySaveStatus.PresidentInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.BaseCommunityPresidentInvalid),
                BaseCommunitySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
