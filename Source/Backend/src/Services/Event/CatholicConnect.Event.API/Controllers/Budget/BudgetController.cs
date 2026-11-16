namespace CatholicConnect.Event.API.Controllers.Budget
{
    /// <summary>
    /// API controller for the budgets of an event: the list with the summary totals, the budget form, the expenses and the expense attachments of an event of the
    /// signed-in user's parish. Every action needs a signed-in user with the right on the Budgets feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IBudgetService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Budgets)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Budget.ControllerDescription)]
    public class BudgetController(IBudgetService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the budgets of an event with the header and the four totals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Budgets page (summary cards and the table).
        /// Request Flow: Client API GET -> BudgetController.GetBudgets() -> IBudgetService.GetBudgetListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.GetBudgetListAsync().
        /// Response Details: Standard ResultArgs holding a BudgetPage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count, the header and the totals.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Budgets feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetBudgets)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.GetBudgetsSummary, Description = EventSwaggerOperationDocs.Budget.GetBudgetsDescription)]
        public async Task<IActionResult> GetBudgets([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetBudgetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one budget with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: Client API GET -> BudgetController.GetBudgetById() -> IBudgetService.GetBudgetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.GetBudgetByIdAsync().
        /// Response Details: Standard ResultArgs holding a BudgetFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier, or 0 for the blank form.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the Budgets feature.</response>
        /// <response code="404">No such event or budget in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetBudgetById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.GetBudgetByIdSummary, Description = EventSwaggerOperationDocs.Budget.GetBudgetByIdDescription)]
        public async Task<IActionResult> GetBudgetById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetBudgetByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the expenses of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: The expense table of the budget form.
        /// Request Flow: Client API GET -> BudgetController.GetExpenses() -> IBudgetService.GetExpenseListAsync() -> Database.
        /// Validation Details: ExpenseQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.GetExpenseListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ExpenseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The event, the budget, paging and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Budgets feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetExpenses)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.GetExpensesSummary, Description = EventSwaggerOperationDocs.Budget.GetExpensesDescription)]
        public async Task<IActionResult> GetExpenses([FromQuery] ExpenseQueryDTO query)
        {
            return ApiResultArgs(await service.GetExpenseListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one expense of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the expense form.
        /// Request Flow: Client API GET -> BudgetController.GetExpenseById() -> IBudgetService.GetExpenseByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.GetExpenseByIdAsync().
        /// Response Details: Standard ResultArgs holding an ExpenseResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The expense.</returns>
        /// <response code="200">The expense.</response>
        /// <response code="403">No right on the Budgets feature.</response>
        /// <response code="404">No such expense of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetExpenseById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.GetExpenseByIdSummary, Description = EventSwaggerOperationDocs.Budget.GetExpenseByIdDescription)]
        public async Task<IActionResult> GetExpenseById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetExpenseByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the attachment of an expense as a file with its original name.
        /// </summary>
        /// <remarks>
        /// Purpose: The download link of the expense table (the app loads it as a blob with the token).
        /// Request Flow: Client API GET -> BudgetController.GetExpenseAttachment() -> IBudgetService.GetExpenseAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.GetExpenseAttachmentAsync().
        /// Response Details: The file (application/pdf, image/png or image/jpeg), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the Budgets feature.</response>
        /// <response code="404">No attachment for this expense in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetExpenseAttachment)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.GetExpenseAttachmentSummary, Description = EventSwaggerOperationDocs.Budget.GetExpenseAttachmentDescription)]
        public async Task<IActionResult> GetExpenseAttachment([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetExpenseAttachmentAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a budget to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> BudgetController.SaveBudget() -> IBudgetService.AddBudgetAsync() -> Database.
        /// Validation Details: BudgetDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.AddBudgetAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>The new budget identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The name is used, the event is Completed or the Budget module is off.</response>
        /// <response code="422">The category is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveBudget)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.SaveBudgetSummary, Description = EventSwaggerOperationDocs.Budget.SaveBudgetDescription)]
        public async Task<IActionResult> SaveBudget([FromQuery] int eventId, [FromBody] BudgetDTO input)
        {
            return ApiResultArgs(await service.AddBudgetAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds an expense to a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: Client API POST -> BudgetController.SaveExpense() -> IBudgetService.AddExpenseAsync() -> Database.
        /// Validation Details: ExpenseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.AddExpenseAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>The new expense identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such event or budget in the parish.</response>
        /// <response code="409">The event is Completed or the Budget module is off.</response>
        /// <response code="422">The payment date is in the future or the expense is more than the balance.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveExpense)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.SaveExpenseSummary, Description = EventSwaggerOperationDocs.Budget.SaveExpenseDescription)]
        public async Task<IActionResult> SaveExpense([FromQuery] int eventId, [FromQuery] int budgetId, [FromBody] ExpenseDTO input)
        {
            return ApiResultArgs(await service.AddExpenseAsync(eventId, budgetId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the attachment of an expense, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment field of the expense form (sent after the expense is saved).
        /// Request Flow: Client API POST (multipart, part "file") -> BudgetController.UploadExpenseAttachment() -> IBudgetService.UploadExpenseAttachmentAsync() -> Database and file folder.
        /// Validation Details: ExpenseAttachmentDTOValidator runs before the action (type, signature, size); FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.UploadExpenseAttachmentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The file is missing, too large or not a PDF, PNG or JPEG file.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such expense of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Budget module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadExpenseAttachment)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.UploadExpenseAttachmentSummary, Description = EventSwaggerOperationDocs.Budget.UploadExpenseAttachmentDescription)]
        public async Task<IActionResult> UploadExpenseAttachment([FromQuery] int eventId, [FromQuery] int id, [FromForm] ExpenseAttachmentDTO input)
        {
            return ApiResultArgs(await service.UploadExpenseAttachmentAsync(eventId, id, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> BudgetController.UpdateBudget() -> IBudgetService.UpdateBudgetAsync() -> Database.
        /// Validation Details: BudgetDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.UpdateBudgetAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such budget of the event in the parish.</response>
        /// <response code="409">The name is used, the event is Completed or the Budget module is off.</response>
        /// <response code="422">The category is not of the parish or the fund allotted is below the expenses.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateBudget)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.UpdateBudgetSummary, Description = EventSwaggerOperationDocs.Budget.UpdateBudgetDescription)]
        public async Task<IActionResult> UpdateBudget([FromQuery] int eventId, [FromQuery] int id, [FromBody] BudgetDTO input)
        {
            return ApiResultArgs(await service.UpdateBudgetAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: Client API PUT -> BudgetController.UpdateExpense() -> IBudgetService.UpdateExpenseAsync() -> Database.
        /// Validation Details: ExpenseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.UpdateExpenseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such expense of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Budget module is off.</response>
        /// <response code="422">The payment date is in the future or the expense is more than the balance.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateExpense)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.UpdateExpenseSummary, Description = EventSwaggerOperationDocs.Budget.UpdateExpenseDescription)]
        public async Task<IActionResult> UpdateExpense([FromQuery] int eventId, [FromQuery] int id, [FromBody] ExpenseDTO input)
        {
            return ApiResultArgs(await service.UpdateExpenseAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes budgets of an event with their expenses and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The multi delete of the Budgets page.
        /// Request Flow: Client API DELETE (body { ids }) -> BudgetController.DeleteBudgets() -> IBudgetService.DeleteBudgetsAsync() -> Database and file folder.
        /// Validation Details: BudgetIdsDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.DeleteBudgetsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget identifiers.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The list is empty, too long or holds an id twice.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">None of the budgets is of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Budget module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteBudgets)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.DeleteBudgetsSummary, Description = EventSwaggerOperationDocs.Budget.DeleteBudgetsDescription)]
        public async Task<IActionResult> DeleteBudgets([FromQuery] int eventId, [FromBody] BudgetIdsDTO input)
        {
            return ApiResultArgs(await service.DeleteBudgetsAsync(eventId, input), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes an expense with its attachment.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an expense row.
        /// Request Flow: Client API DELETE -> BudgetController.DeleteExpense() -> IBudgetService.DeleteExpenseAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.DeleteExpenseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such expense of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Budget module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteExpense)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.DeleteExpenseSummary, Description = EventSwaggerOperationDocs.Budget.DeleteExpenseDescription)]
        public async Task<IActionResult> DeleteExpense([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteExpenseAsync(eventId, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the attachment of an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the attachment field.
        /// Request Flow: Client API DELETE -> BudgetController.DeleteExpenseAttachment() -> IBudgetService.DeleteExpenseAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Budgets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBudgetService.DeleteExpenseAttachmentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Budgets feature.</response>
        /// <response code="404">No such expense of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Budget module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteExpenseAttachment)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Budget.DeleteExpenseAttachmentSummary, Description = EventSwaggerOperationDocs.Budget.DeleteExpenseAttachmentDescription)]
        public async Task<IActionResult> DeleteExpenseAttachment([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteExpenseAttachmentAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
