namespace CatholicConnect.Event.Application.Services.Ticket
{
    /// <summary>
    /// Business-logic implementation of ITicketService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Tickets page and maps the typed procedure outcomes (TicketingSaveStatus) to catalog messages and explicit status codes;
    ///   the parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class TicketService(ITicketRepository repository, UserContextData userContext, ILogger<TicketService> logger): ITicketService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the tickets of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Tickets page.
        /// Request Flow: TicketController.GetTickets() -> TicketService.GetTicketListAsync() -> ITicketRepository.GetTicketListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ITicketRepository.GetTicketListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetTicketListAsync(EventContentQueryDTO query)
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
                    var page = await repository.GetTicketListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetTicketsFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: TicketController.GetTicketById() -> TicketService.GetTicketByIdAsync() -> ITicketRepository.GetTicketByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A ticket of another event or parish, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ITicketRepository.GetTicketByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the ticket; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>ResultArgs containing the ticket.</returns>
        public async Task<ResultArgs> GetTicketByIdAsync(int eventId, int id)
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
                    var row = await repository.GetTicketByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetTicketByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ticket types of the parish for the ticket form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket Type field.
        /// Request Flow: TicketController.GetTicketTypes() -> TicketService.GetTicketTypesAsync() -> ITicketRepository.GetTicketTypesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The repository copies the default ticket types to the parish on the first call; an empty list is a success.
        /// Repository Interaction: Calls ITicketRepository.GetTicketTypesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the ticket types.</returns>
        public async Task<ResultArgs> GetTicketTypesAsync()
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
                    result.ResultData = await repository.GetTicketTypesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetTicketTypesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ticket to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: TicketController.SaveTicket() -> TicketService.AddTicketAsync() -> ITicketRepository.AddTicketAsync().
        /// Validation Details: TicketDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully."; NotFound; Conflict for a ticket type already used (-1), a
        /// Completed event (-6) or a switched-off Registration Form module (-9); UnprocessableEntity for a ticket type not of the parish (-2), a sales period that
        /// ends in the past or after the event (-5), the 51st ticket (-8) or quantities above the participants (-10).
        /// Repository Interaction: Calls ITicketRepository.AddTicketAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddTicketAsync(int eventId, TicketDTO input)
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
                    var saved = await repository.AddTicketAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (TicketingSaveStatus)saved.Result switch
                    {
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.TicketTypeExists),
                        TicketingSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TicketTypeInvalid),
                        TicketingSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TicketSalesPeriodInvalid),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.TicketLimit => (ErrorCodes.UnprocessableEntity, EventMessages.TicketLimit),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled),
                        TicketingSaveStatus.CapacityExceeded => (ErrorCodes.UnprocessableEntity, EventMessages.TicketCapacityExceeded),
                        TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.Done or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveTicketFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: TicketController.UpdateTicket() -> TicketService.UpdateTicketAsync() -> ITicketRepository.UpdateTicketAsync().
        /// Validation Details: TicketDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as the add does: Success with "Updated Successfully."; NotFound (also a ticket that is not of the event);
        /// Conflict (-1, -6, -9); UnprocessableEntity (-2, -5, -10).
        /// Repository Interaction: Calls ITicketRepository.UpdateTicketAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateTicketAsync(int eventId, int id, TicketDTO input)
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
                    var saved = await repository.UpdateTicketAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)saved.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.TicketTypeExists),
                        TicketingSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TicketTypeInvalid),
                        TicketingSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TicketSalesPeriodInvalid),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled),
                        TicketingSaveStatus.CapacityExceeded => (ErrorCodes.UnprocessableEntity, EventMessages.TicketCapacityExceeded),
                        TicketingSaveStatus.TicketLimit or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateTicketFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ticket of an event and its discounts (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a ticket row.
        /// Request Flow: TicketController.DeleteTicket() -> TicketService.DeleteTicketAsync() -> ITicketRepository.DeleteTicketAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event or a switched-off module. The
        /// live discounts of the ticket are flagged deleted with it (decision P4-6).
        /// Repository Interaction: Calls ITicketRepository.DeleteTicketAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteTicketAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteTicketAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)deleted.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled),
                        TicketingSaveStatus.Exists or TicketingSaveStatus.LookupInvalid or TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteTicketFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
