namespace CatholicConnect.Event.Infrastructure.Repositories.Budget
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IBudgetRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Budget_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class BudgetRepository(IDapperHandler dapperHandler, UserContextData userContext): IBudgetRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the budgets of an event with the header and the four totals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Budgets page.
        /// Request Flow: IBudgetService.GetBudgetListAsync() -> BudgetRepository.GetBudgetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the count are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync, then QueryText.BudgetFundRaised for the Fund Raised total.
        /// Response Details: A BudgetPage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<BudgetPage?> GetBudgetListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BudgetManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<BudgetPage>();
                var items = await grid.ReadAsync<BudgetResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            var funds = page is null ? null : await dapperHandler.QueryFirstOrDefaultAsync<EventFundsResult>(QueryText.EventFunds, new { query.EventId }, CommandType.Text);
            page?.FundRaised = (funds?.DonationAmount ?? 0) + (funds?.SponsorshipAmount ?? 0);
            page?.TargetAmount = funds?.TargetAmount;
            return page;
        }

        /// <summary>
        /// Reads one budget with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms.
        /// Request Flow: IBudgetService.GetBudgetByIdAsync() -> BudgetRepository.GetBudgetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the header, the budget (null for id 0 or a budget of another event) and the categories; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A BudgetFormResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier, or 0 for the blank form.</param>
        /// <returns>The form, or null when the event is not of the parish.</returns>
        public async Task<BudgetFormResult?> GetBudgetByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.BudgetManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<BudgetFormResult>();
                var budget = await grid.ReadFirstOrDefaultAsync<BudgetDetailResult>();
                var categories = await grid.ReadAsync<EventLookupResult>();
                header?.Budget = budget;
                header?.Categories = [.. categories];
                return header;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads one page of the expenses of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: The expense table of the budget form.
        /// Request Flow: IBudgetService.GetExpenseListAsync() -> BudgetRepository.GetExpenseListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; a budget that is not of the event (or an event of another parish) gives an empty page.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Ten (expenses) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ExpenseResult.
        /// </remarks>
        /// <param name="query">The event, the budget, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ExpenseResult>> GetExpenseListAsync(ExpenseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Budget.BudgetId, query.BudgetId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BudgetManage, parameters, async grid => new PagedResult<ExpenseResult>
            {
                Items = [.. await grid.ReadAsync<ExpenseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one expense of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The expense form.
        /// Request Flow: IBudgetService.GetExpenseByIdAsync() -> BudgetRepository.GetExpenseByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An expense of another event, or of an event of another parish, is not found.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Nine (expense by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The expense, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The expense, or null.</returns>
        public async Task<ExpenseResult?> GetExpenseByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<ExpenseResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the attachment of an expense for the download.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the attachment.
        /// Request Flow: IBudgetService.GetExpenseAttachmentAsync() and UploadExpenseAttachmentAsync() -> BudgetRepository.GetExpenseAttachmentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result 0 when the expense has no attachment or is not of the event.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Twelve (attachment) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored and the original file names.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ExpenseAttachmentResult> GetExpenseAttachmentAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ExpenseAttachmentResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IBudgetService.AddBudgetAsync() -> BudgetRepository.AddBudgetAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock, the Budget switch, the category and the name; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.One (insert budget) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddBudgetAsync(int eventId, BudgetDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: BudgetLimits.NameMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Budget.EstimatedAmount, input.EstimatedAmount, DbType.Decimal, precision: 18, scale: BudgetLimits.AmountScale);
            parameters.Add(Params.Budget.FundAllotted, input.FundAllotted, DbType.Decimal, precision: 18, scale: BudgetLimits.AmountScale);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: BudgetLimits.NotesMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Inserts an expense of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: IBudgetService.AddExpenseAsync() -> BudgetRepository.AddExpenseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the payment date was validated as yyyy-MM-dd.
        /// Business Logic: The procedure checks the event, the lock, the switch, the budget, the date (not in the future) and the balance; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Six (insert expense) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddExpenseAsync(int eventId, int budgetId, ExpenseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Budget.BudgetId, budgetId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: BudgetLimits.ExpenseNameMaxLength);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: BudgetLimits.AmountScale);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Budget.PaymentDate, ConversionHelper.ToDateOnlyNull(input.PaymentDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IBudgetService.UpdateBudgetAsync() -> BudgetRepository.UpdateBudgetAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure also checks that the fund allotted is not below the expenses; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Two (update budget) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateBudgetAsync(int eventId, int id, BudgetDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: BudgetLimits.NameMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Budget.EstimatedAmount, input.EstimatedAmount, DbType.Decimal, precision: 18, scale: BudgetLimits.AmountScale);
            parameters.Add(Params.Budget.FundAllotted, input.FundAllotted, DbType.Decimal, precision: 18, scale: BudgetLimits.AmountScale);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: BudgetLimits.NotesMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Updates an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: IBudgetService.UpdateExpenseAsync() -> BudgetRepository.UpdateExpenseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the date and the balance without the old amount of the expense; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Seven (update expense) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateExpenseAsync(int eventId, int id, ExpenseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: BudgetLimits.ExpenseNameMaxLength);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: BudgetLimits.AmountScale);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Budget.PaymentDate, ConversionHelper.ToDateOnlyNull(input.PaymentDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets or clears the stored attachment of an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload and remove.
        /// Request Flow: IBudgetService.UploadExpenseAttachmentAsync() and DeleteExpenseAttachmentAsync() -> BudgetRepository.SetExpenseAttachmentAsync() -> SQL Server.
        /// Validation Details: None; the file name is server-chosen.
        /// Business Logic: The procedure checks the event, the lock and the switch and returns the previous file; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Eleven (set attachment) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous FileName, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="attachment">The stored file and original name, both null to remove.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetExpenseAttachmentAsync(int eventId, int id, StoredAttachmentDTO attachment)
        {
            ArgumentNullException.ThrowIfNull(attachment);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, attachment.FileName, DbType.String, size: BadgeLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Budget.AttachmentName, attachment.AttachmentName, DbType.String, size: EventLimits.FileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes budgets of an event with their expenses.
        /// </summary>
        /// <remarks>
        /// Purpose: The multi delete of the Budgets page.
        /// Request Flow: IBudgetService.DeleteBudgetsAsync() -> BudgetRepository.DeleteBudgetsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The ids are sent as one JSON array; the procedure ignores ids that are not of the event and returns the attachment files of the deleted expenses.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Three (delete budgets) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A BudgetDeleteResult.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget identifiers.</param>
        /// <returns>The outcome with the files to remove.</returns>
        public async Task<BudgetDeleteResult> DeleteBudgetsAsync(int eventId, BudgetIdsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Ids, CommonMethods.SerializeObject(input.Ids), DbType.String, size: -1);
            var outcome = await dapperHandler.QueryMultipleAsync(StoredProcedure.BudgetManage, parameters, async grid =>
            {
                var row = await grid.ReadSingleAsync<ContentSaveResult>();
                var files = grid.IsConsumed ? [] : await grid.ReadAsync<string>();
                return new BudgetDeleteResult { Result = row.Result, Files = [.. files] };
            }, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of an expense row.
        /// Request Flow: IBudgetService.DeleteExpenseAsync() -> BudgetRepository.DeleteExpenseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the lock and the switch and returns the attachment of the expense.
        /// Repository Interaction: Runs StoredProcedure.BudgetManage with ActionId DefaultNumber.Eight (delete expense) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the FileName, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteExpenseAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BudgetManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
