namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IWorshipServiceItemService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the schedule items of the worship services, maps the typed procedure outcomes to catalog messages and explicit status
    ///   codes, and logs failures; the parish and the user are the token's, the service of an existing item is the item's (the legacy kept the songs as a comma
    ///   list).
    /// </summary>
    public class WorshipServiceItemService(IWorshipServiceItemRepository repository, UserContextData userContext, ILogger<WorshipServiceItemService> logger): IWorshipServiceItemService
    {
        #region GET Methods

        /// <summary>
        /// Returns the schedule items of a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The Schedule grid of a service.
        /// Request Flow: WorshipServiceItemController.GetWorshipServiceItems() -> WorshipServiceItemService.GetItemsAsync() -> IWorshipServiceItemRepository.GetListAsync().
        /// Validation Details: A non-positive service gives an empty list without a database call; the request must carry a user.
        /// Business Logic: A service of another parish has no items.
        /// Repository Interaction: Calls IWorshipServiceItemRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the items; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the items.</returns>
        public async Task<ResultArgs> GetItemsAsync(int serviceId)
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
                    result.ResultData = serviceId > 0 ? await repository.GetListAsync(serviceId) : new List<WorshipServiceItemListResult>();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetWorshipPlannerFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one schedule item with its song ids.
        /// </summary>
        /// <remarks>
        /// Purpose: The schedule item form.
        /// Request Flow: WorshipServiceItemController.GetWorshipServiceItem() -> WorshipServiceItemService.GetItemAsync() -> IWorshipServiceItemRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: An item of another parish is not found.
        /// Repository Interaction: Calls IWorshipServiceItemRepository.GetByIdAsync().
        /// Response Details: Success with the item; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        public async Task<ResultArgs> GetItemAsync(int id)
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
                    var item = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = item;
                    (result.StatusCode, result.StatusMessage) = item is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetWorshipPlannerFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the schedule item form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Team and Songs selects.
        /// Request Flow: WorshipServiceItemController.GetWorshipServiceItemOptions() -> WorshipServiceItemService.GetOptionsAsync() -> IWorshipServiceItemRepository.GetOptionsAsync().
        /// Validation Details: A non-positive service gives empty lists without a database call; the request must carry a user.
        /// Business Logic: The teams are the service's, the songs the parish's.
        /// Repository Interaction: Calls IWorshipServiceItemRepository.GetOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync(int serviceId)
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
                    result.ResultData = serviceId > 0 ? await repository.GetOptionsAsync(serviceId) : new WorshipServiceItemOptionsResult();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetWorshipPlannerFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a schedule item with its songs.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule item form in add mode.
        /// Request Flow: WorshipServiceItemController.SaveWorshipServiceItem() -> WorshipServiceItemService.AddItemAsync() -> IWorshipServiceItemRepository.AddAsync().
        /// Validation Details: WorshipServiceItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The service must be a live service of the parish, the team a team of that service, the songs songs of the parish, the order number free
        /// in the service; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipServiceItemRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the service.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddItemAsync(WorshipServiceItemDTO input)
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
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((WorshipPlannerSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveWorshipPlannerFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule item and replaces its songs.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule item form in edit mode.
        /// Request Flow: WorshipServiceItemController.UpdateWorshipServiceItem() -> WorshipServiceItemService.UpdateItemAsync() -> IWorshipServiceItemRepository.UpdateAsync().
        /// Validation Details: WorshipServiceItemUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The service is the item's; the same rules as the add; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipServiceItemRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateItemAsync(WorshipServiceItemUpdateDTO input)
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
                    var status = (WorshipPlannerSaveStatus)(await repository.UpdateAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == WorshipPlannerSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveWorshipPlannerFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a schedule item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Schedule grid.
        /// Request Flow: WorshipServiceItemController.DeleteWorshipServiceItem() -> WorshipServiceItemService.DeleteItemAsync() -> IWorshipServiceItemRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Refused while a live rehearsal uses the item.
        /// Repository Interaction: Calls IWorshipServiceItemRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteItemAsync(int id)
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
                    var status = id > 0 ? (WorshipPlannerSaveStatus)(await repository.DeleteAsync(id)).Result : WorshipPlannerSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == WorshipPlannerSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteWorshipPlannerFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_WorshipServiceItem_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipPlannerSaveStatus status)
        {
            return status switch
            {
                WorshipPlannerSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipPlannerSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.WorshipItemOrderExists),
                WorshipPlannerSaveStatus.InUse => (ErrorCodes.Conflict, ParishMessages.WorshipItemInUse),
                WorshipPlannerSaveStatus.ReferenceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.WorshipItemTeamInvalid),
                WorshipPlannerSaveStatus.SongInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.WorshipItemSongInvalid),
                WorshipPlannerSaveStatus.StartTaken => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.RoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
