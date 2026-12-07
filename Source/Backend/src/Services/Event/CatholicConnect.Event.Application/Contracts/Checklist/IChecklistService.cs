namespace CatholicConnect.Event.Application.Contracts.Checklist
{
    /// <summary>
    /// Service interface for the checklist of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Checklist page (list, form, add, edit, delete, complete, important, order); every method answers a ResultArgs
    ///   with an explicit status code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IChecklistService
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole checklist of an event with the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Checklist page.
        /// Request Flow: ChecklistController.GetTasks() -> IChecklistService.GetTaskListAsync() -> IChecklistRepository.GetTaskListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IChecklistRepository.GetTaskListAsync().
        /// Response Details: Success with the list; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        Task<ResultArgs> GetTaskListAsync(int eventId);

        /// <summary>
        /// Returns one task with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the side form.
        /// Request Flow: ChecklistController.GetTaskById() -> IChecklistService.GetTaskByIdAsync() -> IChecklistRepository.GetTaskByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or a task id that is not of the event, answers NotFound.
        /// Repository Interaction: Calls IChecklistRepository.GetTaskByIdAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetTaskByIdAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a task to the checklist.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the side form or the quick add box.
        /// Request Flow: ChecklistController.SaveTask() -> IChecklistService.AddTaskAsync() -> IChecklistRepository.AddTaskAsync().
        /// Validation Details: ChecklistTaskDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, NotFound, Conflict or UnprocessableEntity.
        /// Repository Interaction: Calls IChecklistRepository.AddTaskAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddTaskAsync(int eventId, ChecklistTaskDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the side form.
        /// Request Flow: ChecklistController.UpdateTask() -> IChecklistService.UpdateTaskAsync() -> IChecklistRepository.UpdateTaskAsync().
        /// Validation Details: ChecklistTaskDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add.
        /// Repository Interaction: Calls IChecklistRepository.UpdateTaskAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateTaskAsync(int eventId, int id, ChecklistTaskDTO input);

        /// <summary>
        /// Marks a task completed or pending.
        /// </summary>
        /// <remarks>
        /// Purpose: The complete toggle.
        /// Request Flow: ChecklistController.SetTaskCompleted() -> IChecklistService.SetTaskCompletedAsync() -> IChecklistRepository.SetTaskCompletedAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls IChecklistRepository.SetTaskCompletedAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">True to complete, false to reopen.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetTaskCompletedAsync(int eventId, int id, bool isCompleted);

        /// <summary>
        /// Marks a task important or not.
        /// </summary>
        /// <remarks>
        /// Purpose: The star toggle.
        /// Request Flow: ChecklistController.SetTaskImportant() -> IChecklistService.SetTaskImportantAsync() -> IChecklistRepository.SetTaskImportantAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls IChecklistRepository.SetTaskImportantAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">True to mark important.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetTaskImportantAsync(int eventId, int id, bool isImportant);

        /// <summary>
        /// Sets the status of a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The Task Status column of the checklist grid.
        /// Request Flow: ChecklistController.SetTaskStatus() -> IChecklistService.SetTaskStatusAsync() -> IChecklistRepository.SetTaskStatusAsync().
        /// Validation Details: ChecklistStatusDTOValidator ran before; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls IChecklistRepository.SetTaskStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetTaskStatusAsync(int eventId, int id, ChecklistStatusDTO input);

        /// <summary>
        /// Saves the order of the pending tasks.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Order button.
        /// Request Flow: ChecklistController.SaveTaskOrder() -> IChecklistService.SaveTaskOrderAsync() -> IChecklistRepository.SaveTaskOrderAsync().
        /// Validation Details: ChecklistOrderDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound, Conflict or UnprocessableEntity.
        /// Repository Interaction: Calls IChecklistRepository.SaveTaskOrderAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The pending task identifiers in the new order.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveTaskOrderAsync(int eventId, ChecklistOrderDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a task.
        /// Request Flow: ChecklistController.DeleteTask() -> IChecklistService.DeleteTaskAsync() -> IChecklistRepository.DeleteTaskAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls IChecklistRepository.DeleteTaskAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteTaskAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
