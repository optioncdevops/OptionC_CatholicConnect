namespace CatholicConnect.Event.API.Controllers.Checklist
{
    /// <summary>
    /// API controller for the checklist of an event of the signed-in user's parish: the tasks, their completion, importance and order. Every action needs a signed-in
    /// user with the right on the Checklist feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IChecklistService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Checklist)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Checklist.ControllerDescription)]
    public class ChecklistController(IChecklistService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole checklist of an event with the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checklist page.
        /// Request Flow: Client API GET -> ChecklistController.GetTasks() -> IChecklistService.GetTaskListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.GetTaskListAsync().
        /// Response Details: Standard ResultArgs holding a ChecklistListResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The checklist.</returns>
        /// <response code="200">The checklist.</response>
        /// <response code="403">No right on the Checklist feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetTasks)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.GetTasksSummary, Description = EventSwaggerOperationDocs.Checklist.GetTasksDescription)]
        public async Task<IActionResult> GetTasks([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetTaskListAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one task with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the side form.
        /// Request Flow: Client API GET -> ChecklistController.GetTaskById() -> IChecklistService.GetTaskByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.GetTaskByIdAsync().
        /// Response Details: Standard ResultArgs holding a ChecklistFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier, or 0 for the blank form.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the Checklist feature.</response>
        /// <response code="404">No such event or task in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetTaskById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.GetTaskByIdSummary, Description = EventSwaggerOperationDocs.Checklist.GetTaskByIdDescription)]
        public async Task<IActionResult> GetTaskById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetTaskByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a task to the checklist.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the side form or the quick add box.
        /// Request Flow: Client API POST -> ChecklistController.SaveTask() -> IChecklistService.AddTaskAsync() -> Database.
        /// Validation Details: ChecklistTaskDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.AddTaskAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>The new task identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The name is used, the event has 500 tasks, is Completed or the Checklist module is off.</response>
        /// <response code="422">The category, the user or the due date is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveTask)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.SaveTaskSummary, Description = EventSwaggerOperationDocs.Checklist.SaveTaskDescription)]
        public async Task<IActionResult> SaveTask([FromQuery] int eventId, [FromBody] ChecklistTaskDTO input)
        {
            return ApiResultArgs(await service.AddTaskAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a task.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the side form.
        /// Request Flow: Client API PUT -> ChecklistController.UpdateTask() -> IChecklistService.UpdateTaskAsync() -> Database.
        /// Validation Details: ChecklistTaskDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.UpdateTaskAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The task.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such task of the event in the parish.</response>
        /// <response code="409">The name is used, the event is Completed or the Checklist module is off.</response>
        /// <response code="422">The category, the user or the due date is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateTask)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.UpdateTaskSummary, Description = EventSwaggerOperationDocs.Checklist.UpdateTaskDescription)]
        public async Task<IActionResult> UpdateTask([FromQuery] int eventId, [FromQuery] int id, [FromBody] ChecklistTaskDTO input)
        {
            return ApiResultArgs(await service.UpdateTaskAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks a task completed or pending.
        /// </summary>
        /// <remarks>
        /// Purpose: The complete toggle.
        /// Request Flow: Client API PUT -> ChecklistController.SetTaskCompleted() -> IChecklistService.SetTaskCompletedAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.SetTaskCompletedAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">True to complete, false to reopen.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such task of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Checklist module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetTaskCompleted)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.SetTaskCompletedSummary, Description = EventSwaggerOperationDocs.Checklist.SetTaskCompletedDescription)]
        public async Task<IActionResult> SetTaskCompleted([FromQuery] int eventId, [FromQuery] int id, [FromQuery] bool isCompleted)
        {
            return ApiResultArgs(await service.SetTaskCompletedAsync(eventId, id, isCompleted), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks a task important or not.
        /// </summary>
        /// <remarks>
        /// Purpose: The star toggle.
        /// Request Flow: Client API PUT -> ChecklistController.SetTaskImportant() -> IChecklistService.SetTaskImportantAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.SetTaskImportantAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">True to mark important.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such task of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Checklist module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetTaskImportant)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.SetTaskImportantSummary, Description = EventSwaggerOperationDocs.Checklist.SetTaskImportantDescription)]
        public async Task<IActionResult> SetTaskImportant([FromQuery] int eventId, [FromQuery] int id, [FromQuery] bool isImportant)
        {
            return ApiResultArgs(await service.SetTaskImportantAsync(eventId, id, isImportant), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the status of a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The Task Status column of the checklist grid.
        /// Request Flow: Client API PUT (body { taskStatus }) -> ChecklistController.SetTaskStatus() -> IChecklistService.SetTaskStatusAsync() -> Database.
        /// Validation Details: ChecklistStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.SetTaskStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The status is not Not Started, In Progress or On Hold.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such task of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Checklist module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetTaskStatus)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.SetTaskStatusSummary, Description = EventSwaggerOperationDocs.Checklist.SetTaskStatusDescription)]
        public async Task<IActionResult> SetTaskStatus([FromQuery] int eventId, [FromQuery] int id, [FromBody] ChecklistStatusDTO input)
        {
            return ApiResultArgs(await service.SetTaskStatusAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the order of the pending tasks.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Order button.
        /// Request Flow: Client API PUT (body { ids }) -> ChecklistController.SaveTaskOrder() -> IChecklistService.SaveTaskOrderAsync() -> Database.
        /// Validation Details: ChecklistOrderDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.SaveTaskOrderAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The pending task identifiers in the new order.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The list is empty, too long or holds an id twice.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed or the Checklist module is off.</response>
        /// <response code="422">The list is not exactly the pending tasks of the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SaveTaskOrder)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.SaveTaskOrderSummary, Description = EventSwaggerOperationDocs.Checklist.SaveTaskOrderDescription)]
        public async Task<IActionResult> SaveTaskOrder([FromQuery] int eventId, [FromBody] ChecklistOrderDTO input)
        {
            return ApiResultArgs(await service.SaveTaskOrderAsync(eventId, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a task.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a task.
        /// Request Flow: Client API DELETE -> ChecklistController.DeleteTask() -> IChecklistService.DeleteTaskAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Checklist feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChecklistService.DeleteTaskAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Checklist feature.</response>
        /// <response code="404">No such task of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Checklist module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteTask)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Checklist.DeleteTaskSummary, Description = EventSwaggerOperationDocs.Checklist.DeleteTaskDescription)]
        public async Task<IActionResult> DeleteTask([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteTaskAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
