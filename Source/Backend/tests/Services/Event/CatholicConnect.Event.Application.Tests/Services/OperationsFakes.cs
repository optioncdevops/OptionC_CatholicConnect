namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IBudgetRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeBudgetRepository: IBudgetRepository
    {
        /// <summary>Gets or sets the page answered by GetBudgetListAsync (null: the event is not of the parish).</summary>
        public BudgetPage? Page { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetBudgetByIdAsync (null: the event is not of the parish).</summary>
        public BudgetFormResult? Form { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetExpenseListAsync.</summary>
        public PagedResult<ExpenseResult> Expenses { get; set; } = new();

        /// <summary>Gets or sets the expense answered by GetExpenseByIdAsync.</summary>
        public ExpenseResult? Expense { get; set; }

        /// <summary>Gets or sets the attachment answered by GetExpenseAttachmentAsync.</summary>
        public ExpenseAttachmentResult Attachment { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by DeleteBudgetsAsync.</summary>
        public BudgetDeleteResult DeleteOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the attachments passed to SetExpenseAttachmentAsync, in order.</summary>
        public List<StoredAttachmentDTO> Attachments { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last row identifier (or budget identifier of a new expense) received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<BudgetPage?> GetBudgetListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetBudgetListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<BudgetFormResult?> GetBudgetByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetBudgetByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ExpenseResult>> GetExpenseListAsync(ExpenseQueryDTO query)
        {
            CallNames.Add(nameof(GetExpenseListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Expenses);
        }

        /// <summary>Records the identifiers and returns the configured expense.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured expense.</returns>
        public Task<ExpenseResult?> GetExpenseByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetExpenseByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Expense);
        }

        /// <summary>Records the identifiers and returns the configured attachment.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured attachment.</returns>
        public Task<ExpenseAttachmentResult> GetExpenseAttachmentAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetExpenseAttachmentAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Attachment);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddBudgetAsync(int eventId, BudgetDTO input)
        {
            CallNames.Add(nameof(AddBudgetAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddExpenseAsync(int eventId, int budgetId, ExpenseDTO input)
        {
            CallNames.Add(nameof(AddExpenseAsync));
            (ReceivedEventId, ReceivedId) = (eventId, budgetId);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateBudgetAsync(int eventId, int id, BudgetDTO input)
        {
            CallNames.Add(nameof(UpdateBudgetAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateExpenseAsync(int eventId, int id, ExpenseDTO input)
        {
            CallNames.Add(nameof(UpdateExpenseAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the attachment and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="attachment">The stored attachment.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetExpenseAttachmentAsync(int eventId, int id, StoredAttachmentDTO attachment)
        {
            ArgumentNullException.ThrowIfNull(attachment);
            CallNames.Add(nameof(SetExpenseAttachmentAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            Attachments.Add(attachment);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured delete outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<BudgetDeleteResult> DeleteBudgetsAsync(int eventId, BudgetIdsDTO input)
        {
            CallNames.Add(nameof(DeleteBudgetsAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(DeleteOutcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteExpenseAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteExpenseAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IChecklistRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeChecklistRepository: IChecklistRepository
    {
        /// <summary>Gets or sets the list answered by GetTaskListAsync (null: the event is not of the parish).</summary>
        public ChecklistListResult? List { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetTaskByIdAsync (null: the event is not of the parish).</summary>
        public ChecklistFormResult? Form { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last body or flag received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last task identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the identifier and returns the configured list.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured list.</returns>
        public Task<ChecklistListResult?> GetTaskListAsync(int eventId)
        {
            CallNames.Add(nameof(GetTaskListAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(List);
        }

        /// <summary>Records the identifiers and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<ChecklistFormResult?> GetTaskByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetTaskByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddTaskAsync(int eventId, ChecklistTaskDTO input)
        {
            CallNames.Add(nameof(AddTaskAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateTaskAsync(int eventId, int id, ChecklistTaskDTO input)
        {
            CallNames.Add(nameof(UpdateTaskAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and flag and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">The flag.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetTaskCompletedAsync(int eventId, int id, bool isCompleted)
        {
            CallNames.Add(nameof(SetTaskCompletedAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = isCompleted;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and flag and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">The flag.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetTaskImportantAsync(int eventId, int id, bool isImportant)
        {
            CallNames.Add(nameof(SetTaskImportantAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = isImportant;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the status and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="taskStatus">The status.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetTaskStatusAsync(int eventId, int id, int taskStatus)
        {
            CallNames.Add(nameof(SetTaskStatusAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = taskStatus;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveTaskOrderAsync(int eventId, ChecklistOrderDTO input)
        {
            CallNames.Add(nameof(SaveTaskOrderAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteTaskAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteTaskAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IContactRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeContactRepository: IContactRepository
    {
        /// <summary>Gets or sets the page answered by GetContactListAsync.</summary>
        public PagedResult<ContactResult> Contacts { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetParishUserListAsync.</summary>
        public PagedResult<ParishUserContactResult> Users { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetContactByIdAsync.</summary>
        public ContactFormResult Form { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query, body or flag received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last contact or user identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ContactResult>> GetContactListAsync(ContactQueryDTO query)
        {
            CallNames.Add(nameof(GetContactListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Contacts);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ParishUserContactResult>> GetParishUserListAsync(ContactQueryDTO query)
        {
            CallNames.Add(nameof(GetParishUserListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Users);
        }

        /// <summary>Records the identifier and returns the configured form.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<ContactFormResult> GetContactByIdAsync(int id)
        {
            CallNames.Add(nameof(GetContactByIdAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddContactAsync(ContactDTO input)
        {
            CallNames.Add(nameof(AddContactAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateContactAsync(int id, ContactDTO input)
        {
            CallNames.Add(nameof(UpdateContactAsync));
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and flag and returns the configured outcome.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">The flag.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetContactFavouriteAsync(int id, bool isFavourite)
        {
            CallNames.Add(nameof(SetContactFavouriteAsync));
            ReceivedId = id;
            ReceivedArgument = isFavourite;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and flag and returns the configured outcome.</summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">The flag.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetUserFavouriteAsync(int userId, bool isFavourite)
        {
            CallNames.Add(nameof(SetUserFavouriteAsync));
            ReceivedId = userId;
            ReceivedArgument = isFavourite;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteContactAsync(int id)
        {
            CallNames.Add(nameof(DeleteContactAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Gets or sets the contacts answered by GetEventContactListAsync.</summary>
        public List<EventContactResult> EventContacts { get; set; } = [];

        /// <summary>Records the event identifier and returns the configured contacts.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured contacts.</returns>
        public Task<List<EventContactResult>> GetEventContactListAsync(int eventId)
        {
            CallNames.Add(nameof(GetEventContactListAsync));
            ReceivedId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(EventContacts);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveEventContactsAsync(EventContactsDTO input)
        {
            CallNames.Add(nameof(SaveEventContactsAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ILiveStreamRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeLiveStreamRepository: ILiveStreamRepository
    {
        /// <summary>Gets or sets the list answered by GetLiveStreamListAsync (null: the event is not of the parish).</summary>
        public LiveStreamListResult? List { get; set; } = new();

        /// <summary>Gets or sets the row answered by GetLiveStreamByIdAsync.</summary>
        public LiveStreamResult? Row { get; set; }

        /// <summary>Gets or sets the streams answered by GetParticipantLiveStreamsAsync (null: not a Confirmed booking of the participant).</summary>
        public ParticipantLiveStreamResult? Participant { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last live stream or booking identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the identifier and returns the configured list.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured list.</returns>
        public Task<LiveStreamListResult?> GetLiveStreamListAsync(int eventId)
        {
            CallNames.Add(nameof(GetLiveStreamListAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(List);
        }

        /// <summary>Records the identifiers and returns the configured row.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The configured row.</returns>
        public Task<LiveStreamResult?> GetLiveStreamByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetLiveStreamByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the identifier and returns the configured streams.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The configured streams.</returns>
        public Task<ParticipantLiveStreamResult?> GetParticipantLiveStreamsAsync(int bookingId)
        {
            CallNames.Add(nameof(GetParticipantLiveStreamsAsync));
            ReceivedId = bookingId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Participant);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddLiveStreamAsync(int eventId, LiveStreamDTO input)
        {
            CallNames.Add(nameof(AddLiveStreamAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateLiveStreamAsync(int eventId, int id, LiveStreamDTO input)
        {
            CallNames.Add(nameof(UpdateLiveStreamAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteLiveStreamAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteLiveStreamAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
