namespace CatholicConnect.Event.Application.Services.Budget
{
    /// <summary>
    /// Business-logic implementation of IBudgetService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Budgets pages, maps the typed procedure outcomes (OperationsSaveStatus) to catalog messages and explicit status codes,
    ///   stores, serves and removes the expense attachments under the service file root with server-chosen names, and logs failures; the parish and the user are the
    ///   signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class BudgetService(IBudgetRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<BudgetService> logger): IBudgetService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the budgets of an event with the header and the four totals.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Budgets page (summary cards and the table).
        /// Request Flow: BudgetController.GetBudgets() -> BudgetService.GetBudgetListAsync() -> IBudgetRepository.GetBudgetListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IBudgetRepository.GetBudgetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the BudgetPage; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetBudgetListAsync(EventContentQueryDTO query)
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
                    var page = await repository.GetBudgetListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetBudgetsFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one budget with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: BudgetController.GetBudgetById() -> BudgetService.GetBudgetByIdAsync() -> IBudgetRepository.GetBudgetByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header), or an id above 0 whose budget is not of the event, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IBudgetRepository.GetBudgetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the BudgetFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetBudgetByIdAsync(int eventId, int id)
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
                    var form = await repository.GetBudgetByIdAsync(eventId, id);
                    bool found = form is not null && (id <= 0 || form.Budget is not null);
                    result.StatusCode = found ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound;
                    result.ResultData = found ? form : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetBudgetByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the expenses of a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the expense table of the budget form.
        /// Request Flow: BudgetController.GetExpenses() -> BudgetService.GetExpenseListAsync() -> IBudgetRepository.GetExpenseListAsync().
        /// Validation Details: ExpenseQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A budget that is not of an event of the parish gives an empty page (the procedure reads nothing for it).
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, the budget, paging and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetExpenseListAsync(ExpenseQueryDTO query)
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
                    result.ResultData = await repository.GetExpenseListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetExpensesFailed, query.BudgetId, query.EventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one expense of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the expense form.
        /// Request Flow: BudgetController.GetExpenseById() -> BudgetService.GetExpenseByIdAsync() -> IBudgetRepository.GetExpenseByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An expense of another event or parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the ExpenseResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs containing the expense.</returns>
        public async Task<ResultArgs> GetExpenseByIdAsync(int eventId, int id)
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
                    var row = await repository.GetExpenseByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetExpenseByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the attachment of an expense as a file with its original name.
        /// </summary>
        /// <remarks>
        /// Purpose: The download link of the expense table; the browser never receives a path.
        /// Request Flow: BudgetController.GetExpenseAttachment() -> BudgetService.GetExpenseAttachmentAsync() -> IBudgetRepository.GetExpenseAttachmentAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only (EventFilePaths.ExpenseFolder); the media type follows the stored extension (PDF, PNG or JPEG) and the
        /// download name is the original file name; no attachment, another event or parish, or a missing file (logged) answers NotFound.
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseAttachmentAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetExpenseAttachmentAsync(int eventId, int id)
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
                    var found = await repository.GetExpenseAttachmentAsync(eventId, id);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.ExpenseFolder, found.FileName);
                    if (found.FileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.EventFileMissing, found.FileName, eventId);
                    }

                    if (found.FileName is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        string extension = Path.GetExtension(found.FileName);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(extension, BudgetLimits.PdfExtension, StringComparison.OrdinalIgnoreCase) ? BudgetLimits.PdfContentType : string.Equals(extension, EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : EventFilePaths.JpegContentType,
                            FileName = string.IsNullOrWhiteSpace(found.AttachmentName) ? found.FileName : found.AttachmentName
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetExpenseAttachmentFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a budget to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: BudgetController.SaveBudget() -> BudgetService.AddBudgetAsync() -> IBudgetRepository.AddBudgetAsync().
        /// Validation Details: BudgetDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// name already used in the event, a Completed event or a switched-off Budget module, UnprocessableEntity for a category that is not of the parish.
        /// Repository Interaction: Calls IBudgetRepository.AddBudgetAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddBudgetAsync(int eventId, BudgetDTO input)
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
                    var saved = await repository.AddBudgetAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.BudgetNameExists),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline or OperationsSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveBudgetFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds an expense to a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: BudgetController.SaveExpense() -> BudgetService.AddExpenseAsync() -> IBudgetRepository.AddExpenseAsync().
        /// Validation Details: ExpenseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event or budget that is not of the parish,
        /// Conflict for a Completed event or a switched-off Budget module, UnprocessableEntity for a payment date after today in the event's time zone or an amount
        /// above the balance (pending and paid expenses count against the fund allotted).
        /// Repository Interaction: Calls IBudgetRepository.AddExpenseAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddExpenseAsync(int eventId, int budgetId, ExpenseDTO input)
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
                    var saved = await repository.AddExpenseAsync(eventId, budgetId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.ExpensePaymentDateInvalid),
                        OperationsSaveStatus.OverBalance => (ErrorCodes.UnprocessableEntity, EventMessages.ExpenseOverBalance),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.NotOnline or OperationsSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveExpenseFailed, budgetId, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Uploads the attachment of an expense, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment field of the expense form (sent after the expense is saved).
        /// Request Flow: BudgetController.UploadExpenseAttachment() -> BudgetService.UploadExpenseAttachmentAsync() -> IFileHandlerService.SaveFileAsAsync() and IBudgetRepository.SetExpenseAttachmentAsync().
        /// Validation Details: ExpenseAttachmentDTOValidator ran before the action (type by extension and first bytes, size, name length); the request must carry a user.
        /// Business Logic: Only a Paid expense can carry an attachment (the legacy rule): a Pending expense answers Conflict and nothing is saved. The file is saved first under a server-chosen name in EventFilePaths.ExpenseFolder and recorded second with its original name; when the row is
        /// not changed (not found, Completed, module off, or an exception) the new file is removed again; after a success the previous file is removed (a failed
        /// removal is logged, not shown).
        /// Repository Interaction: Calls IBudgetRepository.GetExpenseByIdAsync() and IBudgetRepository.SetExpenseAttachmentAsync().
        /// Response Details: Success with "Saved Successfully."; BadRequest; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadExpenseAttachmentAsync(int eventId, int id, ExpenseAttachmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.ExpenseAttachmentRequired;
                }
                else
                {
                    var expense = await repository.GetExpenseByIdAsync(eventId, id);
                    if (expense is not null && expense.Status != BudgetLimits.StatusPaid)
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = EventMessages.ExpenseAttachmentNeedsPaid;
                    }
                    else
                    {
                        string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}";
                        await fileHandler.SaveFileAsAsync(input.File, EventFilePaths.ExpenseFolder, fileName);
                        staleFile = fileName;
                        var set = await repository.SetExpenseAttachmentAsync(eventId, id, new StoredAttachmentDTO { FileName = fileName, AttachmentName = Path.GetFileName(input.File.FileName) });
                        (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)set.Result switch
                        {
                            OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                            OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                            OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                            OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                        staleFile = (OperationsSaveStatus)set.Result == OperationsSaveStatus.Done ? set.FileName : fileName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UploadExpenseAttachmentFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.ExpenseFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: BudgetController.UpdateBudget() -> BudgetService.UpdateBudgetAsync() -> IBudgetRepository.UpdateBudgetAsync().
        /// Validation Details: BudgetDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a name already used, a Completed event or a
        /// switched-off module, UnprocessableEntity for a category that is not of the parish or a fund allotted below the expenses of the budget.
        /// Repository Interaction: Calls IBudgetRepository.UpdateBudgetAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The budget.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateBudgetAsync(int eventId, int id, BudgetDTO input)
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
                    var saved = await repository.UpdateBudgetAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.BudgetNameExists),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid),
                        OperationsSaveStatus.AllottedBelowExpenses => (ErrorCodes.UnprocessableEntity, EventMessages.BudgetAllottedBelowExpenses),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateBudgetFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the expense form.
        /// Request Flow: BudgetController.UpdateExpense() -> BudgetService.UpdateExpenseAsync() -> IBudgetRepository.UpdateExpenseAsync().
        /// Validation Details: ExpenseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for a Completed event or a switched-off module,
        /// UnprocessableEntity for a payment date after today or an amount above the balance (the old amount of the expense is not counted).
        /// Repository Interaction: Calls IBudgetRepository.UpdateExpenseAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The expense.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateExpenseAsync(int eventId, int id, ExpenseDTO input)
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
                    var saved = await repository.UpdateExpenseAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.ExpensePaymentDateInvalid),
                        OperationsSaveStatus.OverBalance => (ErrorCodes.UnprocessableEntity, EventMessages.ExpenseOverBalance),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateExpenseFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes budgets of an event with their expenses and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The multi delete of the Budgets page.
        /// Request Flow: BudgetController.DeleteBudgets() -> BudgetService.DeleteBudgetsAsync() -> IBudgetRepository.DeleteBudgetsAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: BudgetIdsDTOValidator ran before the action (1 to 100 ids, each once); the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound when none of the ids is a budget of the event, Conflict for a
        /// Completed event or a switched-off module. The rows go first in one transaction; the attachment files of the deleted expenses are removed afterwards (a failed
        /// removal is logged, not shown).
        /// Repository Interaction: Calls IBudgetRepository.DeleteBudgetsAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The budget identifiers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteBudgetsAsync(int eventId, BudgetIdsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            List<string> staleFiles = [];
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteBudgetsAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)deleted.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFiles = (OperationsSaveStatus)deleted.Result == OperationsSaveStatus.Done ? deleted.Files : [];
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteBudgetsFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            foreach (string staleFile in staleFiles)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.ExpenseFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Deletes an expense with its attachment.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an expense row.
        /// Request Flow: BudgetController.DeleteExpense() -> BudgetService.DeleteExpenseAsync() -> IBudgetRepository.DeleteExpenseAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event or a switched-off module. The row
        /// goes first and its attachment file second (a failed removal is logged, not shown).
        /// Repository Interaction: Calls IBudgetRepository.DeleteExpenseAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteExpenseAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteExpenseAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)deleted.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (OperationsSaveStatus)deleted.Result == OperationsSaveStatus.Done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteExpenseFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.ExpenseFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the attachment of an expense.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the attachment field.
        /// Request Flow: BudgetController.DeleteExpenseAttachment() -> BudgetService.DeleteExpenseAttachmentAsync() -> IBudgetRepository.SetExpenseAttachmentAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the previous file removed second (a failed removal is logged, not shown); an expense without an attachment answers
        /// "Deleted Successfully." as well.
        /// Repository Interaction: Calls IBudgetRepository.SetExpenseAttachmentAsync() with no file.
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteExpenseAttachmentAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var cleared = await repository.SetExpenseAttachmentAsync(eventId, id, new StoredAttachmentDTO());
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)cleared.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.BudgetsDisabled),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (OperationsSaveStatus)cleared.Result == OperationsSaveStatus.Done ? cleared.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteExpenseAttachmentFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.ExpenseFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
