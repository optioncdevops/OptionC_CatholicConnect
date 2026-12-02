namespace CatholicConnect.Event.Infrastructure.Interfaces.Checklist
{
    /// <summary>
    /// Repository interface of the checklist of an event (Event.usp_Checklist_Manage, script 099).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by ChecklistService; the parish and the user come from UserContextData, never from the caller.
    /// </summary>
    public interface IChecklistRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the whole checklist of an event with the header and the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checklist page. Request Flow: IChecklistService -> IChecklistRepository.GetTaskListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: At most 500 tasks, the pending ones in their order, then the completed ones newest first. Repository Interaction: StoredProcedure.ChecklistManage,
        /// ActionId DefaultNumber.Five. Response Details: The list, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The list, or null.</returns>
        Task<ChecklistListResult?> GetTaskListAsync(int eventId);

        /// <summary>
        /// Reads one task with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit side form. Request Flow: IChecklistService -> IChecklistRepository.GetTaskByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: The task categories (node 7) and the active users of the parish. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Four.
        /// Response Details: The form, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier, or 0.</param>
        /// <returns>The form, or null.</returns>
        Task<ChecklistFormResult?> GetTaskByIdAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form or the quick add box. Request Flow: IChecklistService -> IChecklistRepository.AddTaskAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the lock, the switch, the limit, the title, the category, the user and the due date. Repository Interaction:
        /// StoredProcedure.ChecklistManage, ActionId DefaultNumber.One. Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddTaskAsync(int eventId, ChecklistTaskDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form. Request Flow: IChecklistService -> IChecklistRepository.UpdateTaskAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: As the insert; a reopened task goes last in the order. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Two.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateTaskAsync(int eventId, int id, ChecklistTaskDTO input);

        /// <summary>
        /// Marks a task completed or pending.
        /// </summary>
        /// <remarks>
        /// Purpose: The complete toggle. Request Flow: IChecklistService -> IChecklistRepository.SetTaskCompletedAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Stamps or clears the completion. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Six.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">True to complete, false to reopen.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetTaskCompletedAsync(int eventId, int id, bool isCompleted);

        /// <summary>
        /// Marks a task important or not.
        /// </summary>
        /// <remarks>
        /// Purpose: The star toggle. Request Flow: IChecklistService -> IChecklistRepository.SetTaskImportantAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Sets the flag. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Seven.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">True to mark important.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetTaskImportantAsync(int eventId, int id, bool isImportant);

        /// <summary>
        /// Sets the status of a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The Task Status column of the checklist grid. Request Flow: IChecklistService -> IChecklistRepository.SetTaskStatusAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Sets the status. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Nine.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="taskStatus">The status: 0 Not Started, 1 In Progress, 2 On Hold.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetTaskStatusAsync(int eventId, int id, int taskStatus);

        /// <summary>
        /// Saves the order of the pending tasks of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Order button. Request Flow: IChecklistService -> IChecklistRepository.SaveTaskOrderAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The ids must be exactly the pending tasks of the event. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Eight.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The pending task identifiers in the new order.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SaveTaskOrderAsync(int eventId, ChecklistOrderDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a task. Request Flow: IChecklistService -> IChecklistRepository.DeleteTaskAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Hard delete. Repository Interaction: StoredProcedure.ChecklistManage, ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteTaskAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
