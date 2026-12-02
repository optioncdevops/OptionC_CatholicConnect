namespace CatholicConnect.Event.Infrastructure.Repositories.Checklist
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IChecklistRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Checklist_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ChecklistRepository(IDapperHandler dapperHandler, UserContextData userContext): IChecklistRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the whole checklist of an event with the header and the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checklist page.
        /// Request Flow: IChecklistService.GetTaskListAsync() -> ChecklistRepository.GetTaskListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The header and the tasks (at most 500) are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A ChecklistListResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The list, or null when the event is not of the parish.</returns>
        public async Task<ChecklistListResult?> GetTaskListAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.ChecklistManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<ChecklistListResult>();
                var items = grid.IsConsumed ? [] : await grid.ReadAsync<ChecklistTaskResult>();
                header?.Items = [.. items];
                return header;
            }, CommandType.StoredProcedure);
            return list;
        }

        /// <summary>
        /// Reads one task with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit side form.
        /// Request Flow: IChecklistService.GetTaskByIdAsync() -> ChecklistRepository.GetTaskByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the header, the task (null for id 0 or a task of another event), the task categories and the active users of the parish; no header
        /// row answers null.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A ChecklistFormResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier, or 0 for the blank form.</param>
        /// <returns>The form, or null when the event is not of the parish.</returns>
        public async Task<ChecklistFormResult?> GetTaskByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.ChecklistManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<ChecklistFormResult>();
                var task = grid.IsConsumed ? null : await grid.ReadFirstOrDefaultAsync<ChecklistTaskResult>();
                var categories = grid.IsConsumed ? [] : await grid.ReadAsync<EventLookupResult>();
                var contacts = grid.IsConsumed ? [] : await grid.ReadAsync<EventLookupResult>();
                var users = grid.IsConsumed ? [] : await grid.ReadAsync<EventLookupResult>();
                header?.Task = task;
                header?.Categories = [.. categories];
                header?.Contacts = [.. contacts];
                header?.Users = [.. users];
                return header;
            }, CommandType.StoredProcedure);
            return form;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form or the quick add box.
        /// Request Flow: IChecklistService.AddTaskAsync() -> ChecklistRepository.AddTaskAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the due date was validated as yyyy-MM-dd.
        /// Business Logic: The procedure checks the event, the Completed lock, the Checklist switch, the 500-task limit, the title, the category, the user and the due
        /// date; a new pending task goes last; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddTaskAsync(int eventId, ChecklistTaskDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: ChecklistLimits.TitleMaxLength);
            parameters.Add(Params.Checklist.DueDate, ConversionHelper.ToDateOnlyNull(input.DueDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Checklist.AssignedContactId, input.AssignedContactId, DbType.Int32);
            parameters.Add(Params.Checklist.AssignedUserId, input.AssignedUserId, DbType.Int32);
            parameters.Add(Params.Checklist.IsCompleted, input.IsCompleted, DbType.Boolean);
            parameters.Add(Params.Checklist.TaskStatus, input.TaskStatus, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IChecklistService.UpdateTaskAsync() -> ChecklistRepository.UpdateTaskAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the due date was validated as yyyy-MM-dd.
        /// Business Logic: As the insert; an unchanged past due date is kept, a reopened task goes last; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateTaskAsync(int eventId, int id, ChecklistTaskDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: ChecklistLimits.TitleMaxLength);
            parameters.Add(Params.Checklist.DueDate, ConversionHelper.ToDateOnlyNull(input.DueDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Checklist.AssignedContactId, input.AssignedContactId, DbType.Int32);
            parameters.Add(Params.Checklist.AssignedUserId, input.AssignedUserId, DbType.Int32);
            parameters.Add(Params.Checklist.IsCompleted, input.IsCompleted, DbType.Boolean);
            parameters.Add(Params.Checklist.TaskStatus, input.TaskStatus, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Marks a task completed or pending.
        /// </summary>
        /// <remarks>
        /// Purpose: The complete toggle of a task.
        /// Request Flow: IChecklistService.SetTaskCompletedAsync() -> ChecklistRepository.SetTaskCompletedAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure stamps CompletedAt / CompletedBy with the signed-in user, or clears them and puts the task last when it is reopened.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Six (set completed) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">True to complete, false to reopen.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetTaskCompletedAsync(int eventId, int id, bool isCompleted)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Checklist.IsCompleted, isCompleted, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Marks a task important or not.
        /// </summary>
        /// <remarks>
        /// Purpose: The star toggle of a task.
        /// Request Flow: IChecklistService.SetTaskImportantAsync() -> ChecklistRepository.SetTaskImportantAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure sets the flag; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Seven (set important) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">True to mark important.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetTaskImportantAsync(int eventId, int id, bool isImportant)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Checklist.IsImportant, isImportant, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the status of a task (the status dropdown of the grid).
        /// </summary>
        /// <remarks>
        /// Purpose: The Task Status column of the checklist grid.
        /// Request Flow: IChecklistService.SetTaskStatusAsync() -> ChecklistRepository.SetTaskStatusAsync() -> SQL Server.
        /// Validation Details: None; ChecklistStatusDTOValidator ran before.
        /// Business Logic: The procedure sets the status; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Nine (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="taskStatus">The status: 0 Not Started, 1 In Progress, 2 On Hold.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetTaskStatusAsync(int eventId, int id, int taskStatus)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Checklist.TaskStatus, taskStatus, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the order of the pending tasks of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Order button of the pending list.
        /// Request Flow: IChecklistService.SaveTaskOrderAsync() -> ChecklistRepository.SaveTaskOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The ids are sent as one JSON array; the procedure refuses a list that is not exactly the pending tasks of the event and changes nothing.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Eight (save order) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The pending task identifiers in the new order.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SaveTaskOrderAsync(int eventId, ChecklistOrderDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Ids, CommonMethods.SerializeObject(input.Ids), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a task.
        /// Request Flow: IChecklistService.DeleteTaskAsync() -> ChecklistRepository.DeleteTaskAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Hard delete after the event, lock and switch checks.
        /// Repository Interaction: Runs StoredProcedure.ChecklistManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteTaskAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ChecklistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
