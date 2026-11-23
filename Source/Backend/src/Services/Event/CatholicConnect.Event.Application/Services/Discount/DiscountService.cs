namespace CatholicConnect.Event.Application.Services.Discount
{
    /// <summary>
    /// Business-logic implementation of IDiscountService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Discounts page and of the price preview and maps the typed procedure outcomes (TicketingSaveStatus) to catalog
    ///   messages and explicit status codes; the parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class DiscountService(IDiscountRepository repository, UserContextData userContext, ILogger<DiscountService> logger): IDiscountService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the discounts of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Discounts page.
        /// Request Flow: DiscountController.GetDiscounts() -> DiscountService.GetDiscountListAsync() -> IDiscountRepository.GetDiscountListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDiscountRepository.GetDiscountListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDiscountListAsync(EventContentQueryDTO query)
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
                    var page = await repository.GetDiscountListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetDiscountsFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: DiscountController.GetDiscountById() -> DiscountService.GetDiscountByIdAsync() -> IDiscountRepository.GetDiscountByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A discount of another event or parish, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDiscountRepository.GetDiscountByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the discount; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>ResultArgs containing the discount.</returns>
        public async Task<ResultArgs> GetDiscountByIdAsync(int eventId, int id)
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
                    var row = await repository.GetDiscountByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetDiscountByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the live tickets of an event for the Ticket field of the discount form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket field of the discount form and of the price preview.
        /// Request Flow: DiscountController.GetDiscountTickets() -> DiscountService.GetTicketOptionsAsync() -> IDiscountRepository.GetTicketOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish has no ticket: the list is empty (no data of another parish is ever returned).
        /// Repository Interaction: Calls IDiscountRepository.GetTicketOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the tickets.</returns>
        public async Task<ResultArgs> GetTicketOptionsAsync(int eventId)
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
                    result.ResultData = await repository.GetTicketOptionsAsync(eventId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetDiscountTicketsFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the price preview of one order of a ticket.
        /// </summary>
        /// <remarks>
        /// Purpose: Show what an order costs with the discounts that apply today (the staff counterpart of the legacy applyDiscountDetail; the anonymous variant of
        /// the participant portal is phase 5).
        /// Request Flow: DiscountController.GetPricePreview() -> DiscountService.GetPricePreviewAsync() -> IDiscountRepository.GetPricePreviewAsync().
        /// Validation Details: PricePreviewQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The amounts are computed by the procedure; NotFound for a ticket that is not a live ticket of an event of the parish; UnprocessableEntity for
        /// a quantity outside the tickets per order of the ticket.
        /// Repository Interaction: Calls IDiscountRepository.GetPricePreviewAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the preview; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>ResultArgs containing the preview.</returns>
        public async Task<ResultArgs> GetPricePreviewAsync(PricePreviewQueryDTO query)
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
                    var preview = await repository.GetPricePreviewAsync(query);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)preview.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.UnprocessableEntity, EventMessages.PreviewQuantityOutsideOrder),
                        TicketingSaveStatus.Exists or TicketingSaveStatus.LookupInvalid or TicketingSaveStatus.DateInvalid or TicketingSaveStatus.Completed or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.ModuleDisabled or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = (TicketingSaveStatus)preview.Result == TicketingSaveStatus.Done ? preview : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetPricePreviewFailed, query.TicketId, query.EventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a discount to a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DiscountController.SaveDiscount() -> DiscountService.AddDiscountAsync() -> IDiscountRepository.AddDiscountAsync().
        /// Validation Details: DiscountDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully."; NotFound; Conflict for a code already used (-1), a Completed
        /// event (-6), a switched-off Discounts module (-9) or ticket numbers that already have a discount (-11); UnprocessableEntity for a ticket that is not of the
        /// event (-2), a free ticket or a reduction not below the price (-12) and ticket numbers above the quantity (-13).
        /// Repository Interaction: Calls IDiscountRepository.AddDiscountAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddDiscountAsync(int eventId, DiscountDTO input)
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
                    var saved = await repository.AddDiscountAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (TicketingSaveStatus)saved.Result switch
                    {
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.DiscountCodeExists),
                        TicketingSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.DiscountTicketInvalid),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DiscountsDisabled),
                        TicketingSaveStatus.Overlap => (ErrorCodes.Conflict, EventMessages.DiscountOverlap),
                        TicketingSaveStatus.NotBelowPrice => (ErrorCodes.UnprocessableEntity, EventMessages.DiscountNotBelowPrice),
                        TicketingSaveStatus.NumbersAboveQuantity => (ErrorCodes.UnprocessableEntity, EventMessages.DiscountNumbersAboveQuantity),
                        TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.Done or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveDiscountFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DiscountController.UpdateDiscount() -> DiscountService.UpdateDiscountAsync() -> IDiscountRepository.UpdateDiscountAsync().
        /// Validation Details: DiscountDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as the add does: Success with "Updated Successfully."; NotFound (also a discount that is not of the event);
        /// Conflict (-1, -6, -9, -11); UnprocessableEntity (-2, -12, -13).
        /// Repository Interaction: Calls IDiscountRepository.UpdateDiscountAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateDiscountAsync(int eventId, int id, DiscountDTO input)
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
                    var saved = await repository.UpdateDiscountAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)saved.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.DiscountCodeExists),
                        TicketingSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.DiscountTicketInvalid),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DiscountsDisabled),
                        TicketingSaveStatus.Overlap => (ErrorCodes.Conflict, EventMessages.DiscountOverlap),
                        TicketingSaveStatus.NotBelowPrice => (ErrorCodes.UnprocessableEntity, EventMessages.DiscountNotBelowPrice),
                        TicketingSaveStatus.NumbersAboveQuantity => (ErrorCodes.UnprocessableEntity, EventMessages.DiscountNumbersAboveQuantity),
                        TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateDiscountFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a discount of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a discount row.
        /// Request Flow: DiscountController.DeleteDiscount() -> DiscountService.DeleteDiscountAsync() -> IDiscountRepository.DeleteDiscountAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event or a switched-off module.
        /// Repository Interaction: Calls IDiscountRepository.DeleteDiscountAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteDiscountAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteDiscountAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)deleted.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DiscountsDisabled),
                        TicketingSaveStatus.Exists or TicketingSaveStatus.LookupInvalid or TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteDiscountFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
