namespace CatholicConnect.Event.Application.Services.Event
{
    /// <summary>
    /// Business-logic implementation of IEventService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the event pages, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class EventService(IEventRepository repository, UserContextData userContext, ILogger<EventService> logger): IEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Events grid and its tabs.
        /// Request Flow: EventController.GetEvents() -> EventService.GetEventListAsync() -> IEventRepository.GetEventListAsync().
        /// Validation Details: EventQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the values on; the tab comes from the dates on the server clock.
        /// Repository Interaction: Calls IEventRepository.GetEventListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetEventListAsync(EventQueryDTO query)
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
                    result.ResultData = await repository.GetEventListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one event with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: EventController.GetEventById() -> EventService.GetEventByIdAsync() -> IEventRepository.GetEventByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IEventRepository.GetEventByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the event; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs containing the event.</returns>
        public async Task<ResultArgs> GetEventByIdAsync(int id)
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
                    var row = await repository.GetEventByIdAsync(id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventByIdFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the coordinator candidates.
        /// </summary>
        /// <remarks>
        /// Purpose: The coordinator select of the event form.
        /// Request Flow: EventController.GetCoordinators() -> EventService.GetCoordinatorListAsync() -> IEventRepository.GetCoordinatorListAsync().
        /// Validation Details: CoordinatorQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the values on.
        /// Repository Interaction: Calls IEventRepository.GetCoordinatorListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCoordinatorListAsync(CoordinatorQueryDTO query)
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
                    result.ResultData = await repository.GetCoordinatorListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetCoordinatorsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the event form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the event form in one call.
        /// Request Flow: EventController.GetEventOptions() -> EventService.GetEventOptionsAsync() -> IEventRepository.GetEventOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IEventRepository.GetEventOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetEventOptionsAsync()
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
                    result.ResultData = await repository.GetEventOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: EventController.SaveEvent() -> EventService.AddEventAsync() -> IEventRepository.AddEventAsync().
        /// Validation Details: EventDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a duplicate name, UnprocessableEntity for a lookup,
        /// coordinator or date rule and for an event that would be created Completed.
        /// Repository Interaction: Calls IEventRepository.AddEventAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddEventAsync(EventDTO input)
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
                    var saved = await repository.AddEventAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (EventSaveStatus)saved.Result switch
                    {
                        EventSaveStatus.NameExists => (ErrorCodes.Conflict, EventMessages.EventNameExists),
                        EventSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid),
                        EventSaveStatus.CoordinatorInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventCoordinatorInvalid),
                        EventSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventDateInvalid),
                        EventSaveStatus.NotStarted => (ErrorCodes.UnprocessableEntity, EventMessages.EventNotStarted),
                        EventSaveStatus.CurrencyInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.CurrencyInvalid),
                        EventSaveStatus.InUse or EventSaveStatus.Completed or EventSaveStatus.ImageLimit or EventSaveStatus.NotFound or EventSaveStatus.Done or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted or EventSaveStatus.Archived => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveEventFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Copies an event with its setup into a new Planned event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Copy action of the event view page.
        /// Request Flow: EventController.CopyEvent() -> EventService.CopyEventAsync() -> IEventRepository.CopyEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Copied Successfully.", NotFound when the event is not the parish's,
        /// UnprocessableEntity when the parish has no Planned status to give the copy.
        /// Repository Interaction: Calls IEventRepository.CopyEventAsync().
        /// Response Details: Created; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>ResultArgs with the new identifier.</returns>
        public async Task<ResultArgs> CopyEventAsync(int id)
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
                    var copied = await repository.CopyEventAsync(id);
                    (result.StatusCode, result.StatusMessage) = copied.Result > 0 ? (ErrorCodes.Created, EventMessages.EventCopied) : copied.Result == (int)EventSaveStatus.NotFound ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : copied.Result == (int)EventSaveStatus.LookupInvalid ? (ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                    result.ResultData = copied.Result > 0 ? copied.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.CopyEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: EventController.UpdateEvent() -> EventService.UpdateEventAsync() -> IEventRepository.UpdateEventAsync().
        /// Validation Details: EventDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event can be edited until it is Completed, also when it has started (the start date stays as it was once the event has begun). Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a duplicate name or a Completed event,
        /// UnprocessableEntity for a lookup, coordinator, date or completion rule.
        /// Repository Interaction: Calls IEventRepository.UpdateEventAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateEventAsync(int id, EventDTO input)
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
                    var saved = await repository.UpdateEventAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)saved.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.NameExists => (ErrorCodes.Conflict, EventMessages.EventNameExists),
                        EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        EventSaveStatus.Archived => (ErrorCodes.Conflict, EventMessages.EventArchived),
                        EventSaveStatus.CurrencyInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.CurrencyInvalid),
                        EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted => (ErrorCodes.Conflict, EventMessages.EventCurrencyLocked),
                        EventSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid),
                        EventSaveStatus.CoordinatorInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventCoordinatorInvalid),
                        EventSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventDateInvalid),
                        EventSaveStatus.NotStarted => (ErrorCodes.UnprocessableEntity, EventMessages.EventNotStarted),
                        EventSaveStatus.NotUpcoming => (ErrorCodes.Conflict, EventMessages.EventNotUpcoming),
                        EventSaveStatus.InUse or EventSaveStatus.ImageLimit => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the status of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Status buttons of the edit page, including the reopen of a Completed event.
        /// Request Flow: EventController.UpdateEventStatus() -> EventService.UpdateEventStatusAsync() -> IEventRepository.UpdateEventStatusAsync().
        /// Validation Details: EventStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, UnprocessableEntity for a status of another parish and for Completed before the start.
        /// Repository Interaction: Calls IEventRepository.UpdateEventStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateEventStatusAsync(int id, EventStatusDTO input)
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
                    var saved = await repository.UpdateEventStatusAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)saved.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid),
                        EventSaveStatus.NotStarted => (ErrorCodes.UnprocessableEntity, EventMessages.EventNotStarted),
                        EventSaveStatus.OngoingNotStarted => (ErrorCodes.UnprocessableEntity, EventMessages.EventOngoingNotStarted),
                        EventSaveStatus.Archived => (ErrorCodes.Conflict, EventMessages.EventArchived),
                        EventSaveStatus.NameExists or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.InUse or EventSaveStatus.DateInvalid or EventSaveStatus.Completed or EventSaveStatus.ImageLimit or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateEventStatusFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates the greetings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Greetings card of the edit page.
        /// Request Flow: EventController.UpdateGreetings() -> EventService.UpdateGreetingsAsync() -> IEventRepository.UpdateGreetingsAsync().
        /// Validation Details: EventGreetingsDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a Completed event.
        /// Repository Interaction: Calls IEventRepository.UpdateGreetingsAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The two greetings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateGreetingsAsync(int id, EventGreetingsDTO input)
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
                    var saved = await repository.UpdateGreetingsAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)saved.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        EventSaveStatus.Archived => (ErrorCodes.Conflict, EventMessages.EventArchived),
                        EventSaveStatus.NameExists or EventSaveStatus.LookupInvalid or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.InUse or EventSaveStatus.DateInvalid or EventSaveStatus.NotStarted or EventSaveStatus.ImageLimit or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateGreetingsFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Archives an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Archives action of the Events grid.
        /// Request Flow: EventController.ArchiveEvent() -> EventService.ArchiveEventAsync() -> IEventRepository.ArchiveEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Archived Successfully." or NotFound.
        /// Repository Interaction: Calls IEventRepository.ArchiveEventAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ArchiveEventAsync(int id)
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
                    var outcome = await repository.ArchiveEventAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)EventSaveStatus.NotFound ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : outcome.Result > 0 ? (ErrorCodes.Success, EventMessages.EventArchivedSuccessfully) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ArchiveEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Restores an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Restores action of the Events grid.
        /// Request Flow: EventController.RestoreEvent() -> EventService.RestoreEventAsync() -> IEventRepository.RestoreEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Restored Successfully." or NotFound.
        /// Repository Interaction: Calls IEventRepository.RestoreEventAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RestoreEventAsync(int id)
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
                    var outcome = await repository.RestoreEventAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)EventSaveStatus.NotFound ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : outcome.Result > 0 ? (ErrorCodes.Success, EventMessages.EventRestoredSuccessfully) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.RestoreEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: EventController.DeleteEvent() -> EventService.DeleteEventAsync() -> IEventRepository.DeleteEventAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Only an upcoming event can be deleted (the legacy rule): the event is read first and one that has started answers Conflict without calling the procedure.
        /// Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event and for an event in use.
        /// Repository Interaction: Calls IEventRepository.GetEventByIdAsync() and IEventRepository.DeleteEventAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteEventAsync(int id)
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
                    var current = await repository.GetEventByIdAsync(id);
                    var deleted = current is not null && !current.IsCompleted && current.Phase != EventPhase.Upcoming ? new EventSaveResult { Result = (int)EventSaveStatus.NotUpcoming } : await repository.DeleteEventAsync(id);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)deleted.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        EventSaveStatus.InUse => (ErrorCodes.Conflict, EventMessages.EventInUse),
                        EventSaveStatus.NotUpcoming => (ErrorCodes.Conflict, EventMessages.EventNotUpcoming),
                        EventSaveStatus.NameExists or EventSaveStatus.LookupInvalid or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.DateInvalid or EventSaveStatus.NotStarted or EventSaveStatus.ImageLimit or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted or EventSaveStatus.Archived => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
