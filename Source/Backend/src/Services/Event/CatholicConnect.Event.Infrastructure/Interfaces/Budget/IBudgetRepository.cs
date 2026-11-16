namespace CatholicConnect.Event.Infrastructure.Interfaces.Budget
{
    /// <summary>
    /// Repository interface of the budgets and expenses of an event (Event.usp_Budget_Manage, script 098).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by BudgetService; the parish and the user come from UserContextData, never from the caller.
    /// </summary>
    public interface IBudgetRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the budgets of an event with the header and the four totals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Budgets page. Request Flow: IBudgetService -> IBudgetRepository.GetBudgetListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Paging, search and sort as given. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Five.
        /// Response Details: The page, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null.</returns>
        Task<BudgetPage?> GetBudgetListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads one budget with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms. Request Flow: IBudgetService -> IBudgetRepository.GetBudgetByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: The categories of node 2 are seeded once. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Four.
        /// Response Details: The form, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier, or 0.</param>
        /// <returns>The form, or null.</returns>
        Task<BudgetFormResult?> GetBudgetByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads one page of the expenses of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: The expense table of the budget form. Request Flow: IBudgetService -> IBudgetRepository.GetExpenseListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: A budget that is not of the event gives an empty page. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Ten.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The event, the budget, paging and sort values.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<ExpenseResult>> GetExpenseListAsync(ExpenseQueryDTO query);

        /// <summary>
        /// Reads one expense of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The expense form. Request Flow: IBudgetService -> IBudgetRepository.GetExpenseByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: An expense of another event is not found. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Nine.
        /// Response Details: The expense, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The expense, or null.</returns>
        Task<ExpenseResult?> GetExpenseByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads the attachment of an expense for the download.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the attachment. Request Flow: IBudgetService -> IBudgetRepository.GetExpenseAttachmentAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Result 0 when there is none or the expense is not of the event. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Twelve.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ExpenseAttachmentResult> GetExpenseAttachmentAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form. Request Flow: IBudgetService -> IBudgetRepository.AddBudgetAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The creator is the signed-in user. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.One.
        /// Response Details: The new id or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddBudgetAsync(int eventId, BudgetDTO input);

        /// <summary>
        /// Inserts an expense of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form. Request Flow: IBudgetService -> IBudgetRepository.AddExpenseAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the balance and the date. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Six.
        /// Response Details: The new id or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddExpenseAsync(int eventId, int budgetId, ExpenseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form. Request Flow: IBudgetService -> IBudgetRepository.UpdateBudgetAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The updater is the signed-in user. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Two.
        /// Response Details: 1 or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateBudgetAsync(int eventId, int id, BudgetDTO input);

        /// <summary>
        /// Updates an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form. Request Flow: IBudgetService -> IBudgetRepository.UpdateExpenseAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the balance and the date. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Seven.
        /// Response Details: 1 or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateExpenseAsync(int eventId, int id, ExpenseDTO input);

        /// <summary>
        /// Sets or clears the stored attachment of an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload and remove. Request Flow: IBudgetService -> IBudgetRepository.SetExpenseAttachmentAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Returns the previous file so the service removes it. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1 with the previous FileName, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="attachment">The stored file and original name, both null to remove.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetExpenseAttachmentAsync(int eventId, int id, StoredAttachmentDTO attachment);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes budgets of an event with their expenses.
        /// </summary>
        /// <remarks>
        /// Purpose: The multi delete. Request Flow: IBudgetService -> IBudgetRepository.DeleteBudgetsAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The ids are sent as one JSON array. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Three.
        /// Response Details: The result and the attachment files to remove.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget identifiers.</param>
        /// <returns>The outcome.</returns>
        Task<BudgetDeleteResult> DeleteBudgetsAsync(int eventId, BudgetIdsDTO input);

        /// <summary>
        /// Deletes an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of an expense row. Request Flow: IBudgetService -> IBudgetRepository.DeleteExpenseAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Returns its attachment so the service removes it. Repository Interaction: StoredProcedure.BudgetManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1 with the FileName, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteExpenseAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
