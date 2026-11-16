namespace CatholicConnect.Event.Application.Contracts.Budget
{
    /// <summary>
    /// Service interface for the budgets and expenses of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Budgets pages (budget list with the summary totals, budget form, expenses, expense attachment); every method
    ///   answers a ResultArgs with an explicit status code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IBudgetService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the budgets of an event with the header and the four totals.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Budgets page.
        /// Request Flow: BudgetController.GetBudgets() -> IBudgetService.GetBudgetListAsync() -> IBudgetRepository.GetBudgetListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IBudgetRepository.GetBudgetListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetBudgetListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one budget with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: BudgetController.GetBudgetById() -> IBudgetService.GetBudgetByIdAsync() -> IBudgetRepository.GetBudgetByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or a budget id that is not of the event, answers NotFound.
        /// Repository Interaction: Calls IBudgetRepository.GetBudgetByIdAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetBudgetByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns one page of the expenses of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the expense table of the budget form.
        /// Request Flow: BudgetController.GetExpenses() -> IBudgetService.GetExpenseListAsync() -> IBudgetRepository.GetExpenseListAsync().
        /// Validation Details: ExpenseQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A budget that is not of an event of the parish gives an empty page.
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, the budget, paging and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetExpenseListAsync(ExpenseQueryDTO query);

        /// <summary>
        /// Returns one expense of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the expense form.
        /// Request Flow: BudgetController.GetExpenseById() -> IBudgetService.GetExpenseByIdAsync() -> IBudgetRepository.GetExpenseByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An expense of another event or parish answers NotFound.
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseByIdAsync().
        /// Response Details: Success with the expense; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs containing the expense.</returns>
        Task<ResultArgs> GetExpenseByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the attachment of an expense as a file with its original name.
        /// </summary>
        /// <remarks>
        /// Purpose: The download link of the expense table.
        /// Request Flow: BudgetController.GetExpenseAttachment() -> IBudgetService.GetExpenseAttachmentAsync() -> IBudgetRepository.GetExpenseAttachmentAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: No attachment, another event or parish, or a missing file answers NotFound.
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseAttachmentAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetExpenseAttachmentAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a budget to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: BudgetController.SaveBudget() -> IBudgetService.AddBudgetAsync() -> IBudgetRepository.AddBudgetAsync().
        /// Validation Details: BudgetDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, NotFound, Conflict (name, Completed, module off) or UnprocessableEntity (category).
        /// Repository Interaction: Calls IBudgetRepository.AddBudgetAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddBudgetAsync(int eventId, BudgetDTO input);

        /// <summary>
        /// Adds an expense to a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: BudgetController.SaveExpense() -> IBudgetService.AddExpenseAsync() -> IBudgetRepository.AddExpenseAsync().
        /// Validation Details: ExpenseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, NotFound, Conflict (Completed, module off) or UnprocessableEntity (date, balance).
        /// Repository Interaction: Calls IBudgetRepository.AddExpenseAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddExpenseAsync(int eventId, int budgetId, ExpenseDTO input);

        /// <summary>
        /// Uploads the attachment of an expense, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment field of the expense form (sent after the expense is saved).
        /// Request Flow: BudgetController.UploadExpenseAttachment() -> IBudgetService.UploadExpenseAttachmentAsync() -> IBudgetRepository.SetExpenseAttachmentAsync().
        /// Validation Details: ExpenseAttachmentDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, then records it; the previous file is removed.
        /// Repository Interaction: Calls IBudgetRepository.SetExpenseAttachmentAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadExpenseAttachmentAsync(int eventId, int id, ExpenseAttachmentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: BudgetController.UpdateBudget() -> IBudgetService.UpdateBudgetAsync() -> IBudgetRepository.UpdateBudgetAsync().
        /// Validation Details: BudgetDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, and UnprocessableEntity when the fund allotted would fall below the expenses.
        /// Repository Interaction: Calls IBudgetRepository.UpdateBudgetAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateBudgetAsync(int eventId, int id, BudgetDTO input);

        /// <summary>
        /// Updates an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: BudgetController.UpdateExpense() -> IBudgetService.UpdateExpenseAsync() -> IBudgetRepository.UpdateExpenseAsync().
        /// Validation Details: ExpenseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add.
        /// Repository Interaction: Calls IBudgetRepository.UpdateExpenseAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateExpenseAsync(int eventId, int id, ExpenseDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes budgets of an event with their expenses and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The multi delete of the Budgets page.
        /// Request Flow: BudgetController.DeleteBudgets() -> IBudgetService.DeleteBudgetsAsync() -> IBudgetRepository.DeleteBudgetsAsync().
        /// Validation Details: BudgetIdsDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The rows are deleted first and the attachment files removed second.
        /// Repository Interaction: Calls IBudgetRepository.DeleteBudgetsAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget identifiers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteBudgetsAsync(int eventId, BudgetIdsDTO input);

        /// <summary>
        /// Deletes an expense with its attachment.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an expense row.
        /// Request Flow: BudgetController.DeleteExpense() -> IBudgetService.DeleteExpenseAsync() -> IBudgetRepository.DeleteExpenseAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is deleted first and the attachment file removed second.
        /// Repository Interaction: Calls IBudgetRepository.DeleteExpenseAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteExpenseAsync(int eventId, int id);

        /// <summary>
        /// Removes the attachment of an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the attachment field.
        /// Request Flow: BudgetController.DeleteExpenseAttachment() -> IBudgetService.DeleteExpenseAttachmentAsync() -> IBudgetRepository.SetExpenseAttachmentAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the file removed second.
        /// Repository Interaction: Calls IBudgetRepository.SetExpenseAttachmentAsync() with no file.
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteExpenseAttachmentAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
