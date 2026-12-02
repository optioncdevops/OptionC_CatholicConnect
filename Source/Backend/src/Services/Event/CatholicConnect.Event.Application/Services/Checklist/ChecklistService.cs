namespace CatholicConnect.Event.Application.Services.Checklist
{
    /// <summary>
    /// Business-logic implementation of IChecklistService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Checklist page, maps the typed procedure outcomes (OperationsSaveStatus) to catalog messages and explicit status codes
    ///   and logs failures; the parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class ChecklistService(IChecklistRepository repository, UserContextData userContext, ILogger<ChecklistService> logger): IChecklistService
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole checklist of an event with the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Checklist page (pending list in order, completed list newest first).
        /// Request Flow: ChecklistController.GetTasks() -> ChecklistService.GetTaskListAsync() -> IChecklistRepository.GetTaskListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found."; the list is bounded at 500 tasks (rule 0.28.2).
        /// Repository Interaction: Calls IChecklistRepository.GetTaskListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the ChecklistListResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetTaskListAsync(int eventId)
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
                    var list = await repository.GetTaskListAsync(eventId);
                    result.StatusCode = list is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = list is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = list;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetTasksFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one task with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the side form (task categories and the active users of the parish).
        /// Request Flow: ChecklistController.GetTaskById() -> ChecklistService.GetTaskByIdAsync() -> IChecklistRepository.GetTaskByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header), or an id above 0 whose task is not of the event, answers NotFound with "No record found.".
        /// Repository Interaction: Calls IChecklistRepository.GetTaskByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the ChecklistFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetTaskByIdAsync(int eventId, int id)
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
                    var form = await repository.GetTaskByIdAsync(eventId, id);
                    bool found = form is not null && (id <= 0 || form.Task is not null);
                    result.StatusCode = found ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound;
                    result.ResultData = found ? form : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetTaskByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a task to the checklist.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the side form or the quick add box.
        /// Request Flow: ChecklistController.SaveTask() -> ChecklistService.AddTaskAsync() -> IChecklistRepository.AddTaskAsync().
        /// Validation Details: ChecklistTaskDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// title already used in the event, the 500-task limit, a Completed event or a switched-off Checklist module, UnprocessableEntity for a task category that is not
        /// of the parish, an assigned user who is not an active user of the parish, or a due date outside today to the event's last day.
        /// Repository Interaction: Calls IChecklistRepository.AddTaskAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddTaskAsync(int eventId, ChecklistTaskDTO input)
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
                    var saved = await repository.AddTaskAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.TaskTitleExists),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid),
                        OperationsSaveStatus.UserInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TaskAssigneeInvalid),
                        OperationsSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TaskDueDateOutOfRange),
                        OperationsSaveStatus.Limit => (ErrorCodes.Conflict, EventMessages.TaskLimit),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline or OperationsSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveTaskFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the side form.
        /// Request Flow: ChecklistController.UpdateTask() -> ChecklistService.UpdateTaskAsync() -> IChecklistRepository.UpdateTaskAsync().
        /// Validation Details: ChecklistTaskDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as the add, with Success and "Updated successfully."; an unchanged past due date is kept by the procedure.
        /// Repository Interaction: Calls IChecklistRepository.UpdateTaskAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateTaskAsync(int eventId, int id, ChecklistTaskDTO input)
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
                    var saved = await repository.UpdateTaskAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.TaskTitleExists),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid),
                        OperationsSaveStatus.UserInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TaskAssigneeInvalid),
                        OperationsSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TaskDueDateOutOfRange),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateTaskFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks a task completed or pending.
        /// </summary>
        /// <remarks>
        /// Purpose: The complete toggle of a task.
        /// Request Flow: ChecklistController.SetTaskCompleted() -> ChecklistService.SetTaskCompletedAsync() -> IChecklistRepository.SetTaskCompletedAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound, Conflict for a Completed event or a switched-off module.
        /// Repository Interaction: Calls IChecklistRepository.SetTaskCompletedAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">True to complete, false to reopen.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetTaskCompletedAsync(int eventId, int id, bool isCompleted)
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
                    var saved = await repository.SetTaskCompletedAsync(eventId, id, isCompleted);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateTaskFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the status of a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The Task Status column of the checklist grid.
        /// Request Flow: ChecklistController.SetTaskStatus() -> ChecklistService.SetTaskStatusAsync() -> IChecklistRepository.SetTaskStatusAsync().
        /// Validation Details: ChecklistStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound, Conflict for a Completed event or a switched-off module.
        /// Repository Interaction: Calls IChecklistRepository.SetTaskStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetTaskStatusAsync(int eventId, int id, ChecklistStatusDTO input)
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
                    var saved = await repository.SetTaskStatusAsync(eventId, id, input.TaskStatus);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateTaskFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks a task important or not.
        /// </summary>
        /// <remarks>
        /// Purpose: The star toggle of a task.
        /// Request Flow: ChecklistController.SetTaskImportant() -> ChecklistService.SetTaskImportantAsync() -> IChecklistRepository.SetTaskImportantAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound, Conflict for a Completed event or a switched-off module.
        /// Repository Interaction: Calls IChecklistRepository.SetTaskImportantAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">True to mark important.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetTaskImportantAsync(int eventId, int id, bool isImportant)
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
                    var saved = await repository.SetTaskImportantAsync(eventId, id, isImportant);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateTaskFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the order of the pending tasks.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Order button of the pending list.
        /// Request Flow: ChecklistController.SaveTaskOrder() -> ChecklistService.SaveTaskOrderAsync() -> IChecklistRepository.SaveTaskOrderAsync().
        /// Validation Details: ChecklistOrderDTOValidator ran before the action (1 to 500 ids, each once); the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Saved successfully.", NotFound, Conflict for a Completed event or a switched-off module,
        /// UnprocessableEntity when the ids are not exactly the pending tasks of the event (nothing changes).
        /// Repository Interaction: Calls IChecklistRepository.SaveTaskOrderAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The pending task identifiers in the new order.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveTaskOrderAsync(int eventId, ChecklistOrderDTO input)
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
                    var saved = await repository.SaveTaskOrderAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.TaskOrderMismatch),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveTaskOrderFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a task.
        /// Request Flow: ChecklistController.DeleteTask() -> ChecklistService.DeleteTaskAsync() -> IChecklistRepository.DeleteTaskAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted successfully.", NotFound, Conflict for a Completed event or a switched-off module.
        /// Repository Interaction: Calls IChecklistRepository.DeleteTaskAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteTaskAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteTaskAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)deleted.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.ChecklistDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteTaskFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
