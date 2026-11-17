namespace CatholicConnect.Event.Application.Services.InKindItem
{
    /// <summary>
    /// Business-logic implementation of IInKindItemService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the In-Kind Gifts page (items and donor gifts), maps the typed procedure outcomes (DonationSaveStatus) to catalog messages and
    ///   explicit status codes and logs failures; the parish and the user are the signed-in user's (in the repository), never a value of the request. The items and gifts
    ///   are the Event service's own records (decision P8-1): nothing of the Donor service is read or written.
    /// </summary>
    public class InKindItemService(IInKindItemRepository repository, UserContextData userContext, ILogger<InKindItemService> logger): IInKindItemService
    {
        #region GET Methods

        /// <summary>
        /// Returns the in-kind items of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the In-Kind Gifts page.
        /// Request Flow: InKindItemController.GetInKindItems() -> InKindItemService.GetInKindItemListAsync() -> IInKindItemRepository.GetInKindItemListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found."; the list is bounded at 200 items (rule 0.28.2).
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindItemListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the InKindItemListResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetInKindItemListAsync(int eventId)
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
                    var list = await repository.GetInKindItemListAsync(eventId);
                    result.StatusCode = list is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = list is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = list;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetInKindItemsFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one in-kind item of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit item form.
        /// Request Flow: InKindItemController.GetInKindItemById() -> InKindItemService.GetInKindItemByIdAsync() -> IInKindItemRepository.GetInKindItemByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header), or an item that is not of the event, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindItemByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the InKindItemFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetInKindItemByIdAsync(int eventId, int id)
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
                    var form = await repository.GetInKindItemByIdAsync(eventId, id);
                    bool found = form?.Item is not null;
                    result.StatusCode = found ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound;
                    result.ResultData = found ? form : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetInKindItemByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the donor gifts of an item.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the donor gifts dialog (the legacy "View In Kind Gifts" modal).
        /// Request Flow: InKindItemController.GetInKindGifts() -> InKindItemService.GetInKindGiftListAsync() -> IInKindItemRepository.GetInKindGiftListAsync().
        /// Validation Details: InKindGiftQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An item that is not of an event of the parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindGiftListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the InKindGiftPage; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, the item, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInKindGiftListAsync(InKindGiftQueryDTO query)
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
                    var page = await repository.GetInKindGiftListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetInKindGiftsFailed, query.ItemId, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one donor gift of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit gift form.
        /// Request Flow: InKindItemController.GetInKindGiftById() -> InKindItemService.GetInKindGiftByIdAsync() -> IInKindItemRepository.GetInKindGiftByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A gift of another event or parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInKindItemRepository.GetInKindGiftByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the InKindGiftResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>ResultArgs containing the gift.</returns>
        public async Task<ResultArgs> GetInKindGiftByIdAsync(int eventId, int id)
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
                    var row = await repository.GetInKindGiftByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetInKindGiftByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an in-kind item to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add item form.
        /// Request Flow: InKindItemController.SaveInKindItem() -> InKindItemService.AddInKindItemAsync() -> IInKindItemRepository.AddInKindItemAsync().
        /// Validation Details: InKindItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// name already used, a Completed event, a switched-off In-Kind Gifts module or the 200-item limit.
        /// Repository Interaction: Calls IInKindItemRepository.AddInKindItemAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddInKindItemAsync(int eventId, InKindItemDTO input)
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
                    var saved = await repository.AddInKindItemAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.InKindItemNameExists),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.Limit => (ErrorCodes.Conflict, EventMessages.InKindItemLimit),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.DateInvalid or DonationSaveStatus.ItemInactive or DonationSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveInKindItemFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a donor gift to an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add gift form.
        /// Request Flow: InKindItemController.SaveInKindGift() -> InKindItemService.AddInKindGiftAsync() -> IInKindItemRepository.AddInKindGiftAsync().
        /// Validation Details: InKindGiftDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event or item that is not of the parish, Conflict
        /// for a Completed event, a switched-off In-Kind Gifts module or an inactive item, UnprocessableEntity for a date in the future.
        /// Repository Interaction: Calls IInKindItemRepository.AddInKindGiftAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddInKindGiftAsync(int eventId, int itemId, InKindGiftDTO input)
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
                    var saved = await repository.AddInKindGiftAsync(eventId, itemId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.InKindGiftDateInvalid),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.ItemInactive => (ErrorCodes.Conflict, EventMessages.InKindItemInactive),
                        DonationSaveStatus.Exists or DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.Limit or DonationSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveInKindGiftFailed, itemId, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit item form.
        /// Request Flow: InKindItemController.UpdateInKindItem() -> InKindItemService.UpdateInKindItemAsync() -> IInKindItemRepository.UpdateInKindItemAsync().
        /// Validation Details: InKindItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a name used by another item, a Completed event or a
        /// switched-off In-Kind Gifts module.
        /// Repository Interaction: Calls IInKindItemRepository.UpdateInKindItemAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateInKindItemAsync(int eventId, int id, InKindItemDTO input)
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
                    var saved = await repository.UpdateInKindItemAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.InKindItemNameExists),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.DateInvalid or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateInKindItemFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Activates or deactivates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: The activate / deactivate action of an item (the legacy deactivate-donation-inkind-detailsById).
        /// Request Flow: InKindItemController.SetInKindItemActive() -> InKindItemService.SetInKindItemActiveAsync() -> IInKindItemRepository.SetInKindItemActiveAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a Completed event or a switched-off In-Kind Gifts module.
        /// Repository Interaction: Calls IInKindItemRepository.SetInKindItemActiveAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">True to activate, false to deactivate.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetInKindItemActiveAsync(int eventId, int id, bool isActive)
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
                    var saved = await repository.SetInKindItemActiveAsync(eventId, id, isActive);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.DateInvalid or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SetInKindItemActiveFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit gift form.
        /// Request Flow: InKindItemController.UpdateInKindGift() -> InKindItemService.UpdateInKindGiftAsync() -> IInKindItemRepository.UpdateInKindGiftAsync().
        /// Validation Details: InKindGiftDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a Completed event or a switched-off In-Kind Gifts
        /// module, UnprocessableEntity for a date in the future.
        /// Repository Interaction: Calls IInKindItemRepository.UpdateInKindGiftAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateInKindGiftAsync(int eventId, int id, InKindGiftDTO input)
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
                    var saved = await repository.UpdateInKindGiftAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.InKindGiftDateInvalid),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateInKindGiftFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an in-kind item that has no gifts.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an item.
        /// Request Flow: InKindItemController.DeleteInKindItem() -> InKindItemService.DeleteInKindItemAsync() -> IInKindItemRepository.DeleteInKindItemAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for an item that has donor gifts (deactivate it instead), a
        /// Completed event or a switched-off In-Kind Gifts module.
        /// Repository Interaction: Calls IInKindItemRepository.DeleteInKindItemAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteInKindItemAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteInKindItemAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)deleted.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.InUse => (ErrorCodes.Conflict, EventMessages.InKindItemInUse),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.LookupInvalid or DonationSaveStatus.DateInvalid or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteInKindItemFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a gift.
        /// Request Flow: InKindItemController.DeleteInKindGift() -> InKindItemService.DeleteInKindGiftAsync() -> IInKindItemRepository.DeleteInKindGiftAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event or a switched-off In-Kind Gifts module.
        /// Repository Interaction: Calls IInKindItemRepository.DeleteInKindGiftAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteInKindGiftAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteInKindGiftAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)deleted.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.DateInvalid or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteInKindGiftFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
