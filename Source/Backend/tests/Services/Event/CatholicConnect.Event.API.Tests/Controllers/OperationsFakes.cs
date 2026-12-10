namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IBudgetService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeBudgetService: FakeTicketingService, IBudgetService
    {
        /// <summary>Records GetBudgetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBudgetListAsync(EventContentQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetBudgetListAsync), 0, 0);
        }

        /// <summary>Records GetBudgetByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBudgetByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetBudgetByIdAsync), eventId, id);
        }

        /// <summary>Records GetExpenseListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetExpenseListAsync(ExpenseQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetExpenseListAsync), 0, 0);
        }

        /// <summary>Records GetExpenseByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetExpenseByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetExpenseByIdAsync), eventId, id);
        }

        /// <summary>Records GetExpenseAttachmentAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetExpenseAttachmentAsync(int eventId, int id)
        {
            return Record(nameof(GetExpenseAttachmentAsync), eventId, id);
        }

        /// <summary>Records AddBudgetAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddBudgetAsync(int eventId, BudgetDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddBudgetAsync), eventId, 0);
        }

        /// <summary>Records AddExpenseAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="budgetId">The budget identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddExpenseAsync(int eventId, int budgetId, ExpenseDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddExpenseAsync), eventId, budgetId);
        }

        /// <summary>Records UploadExpenseAttachmentAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadExpenseAttachmentAsync(int eventId, int id, ExpenseAttachmentDTO input)
        {
            LastArgument = input;
            return Record(nameof(UploadExpenseAttachmentAsync), eventId, id);
        }

        /// <summary>Records UpdateBudgetAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The budget identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateBudgetAsync(int eventId, int id, BudgetDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateBudgetAsync), eventId, id);
        }

        /// <summary>Records UpdateExpenseAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateExpenseAsync(int eventId, int id, ExpenseDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateExpenseAsync), eventId, id);
        }

        /// <summary>Records DeleteBudgetsAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteBudgetsAsync(int eventId, BudgetIdsDTO input)
        {
            LastArgument = input;
            return Record(nameof(DeleteBudgetsAsync), eventId, 0);
        }

        /// <summary>Records DeleteExpenseAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteExpenseAsync(int eventId, int id)
        {
            return Record(nameof(DeleteExpenseAsync), eventId, id);
        }

        /// <summary>Records DeleteExpenseAttachmentAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The expense identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteExpenseAttachmentAsync(int eventId, int id)
        {
            return Record(nameof(DeleteExpenseAttachmentAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IChecklistService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeChecklistService: FakeTicketingService, IChecklistService
    {
        /// <summary>Records GetTaskListAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTaskListAsync(int eventId)
        {
            return Record(nameof(GetTaskListAsync), eventId, 0);
        }

        /// <summary>Records GetTaskByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTaskByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetTaskByIdAsync), eventId, id);
        }

        /// <summary>Records AddTaskAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddTaskAsync(int eventId, ChecklistTaskDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddTaskAsync), eventId, 0);
        }

        /// <summary>Records UpdateTaskAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateTaskAsync(int eventId, int id, ChecklistTaskDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateTaskAsync), eventId, id);
        }

        /// <summary>Records SetTaskCompletedAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isCompleted">The flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetTaskCompletedAsync(int eventId, int id, bool isCompleted)
        {
            LastArgument = isCompleted;
            return Record(nameof(SetTaskCompletedAsync), eventId, id);
        }

        /// <summary>Records SetTaskImportantAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="isImportant">The flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetTaskImportantAsync(int eventId, int id, bool isImportant)
        {
            LastArgument = isImportant;
            return Record(nameof(SetTaskImportantAsync), eventId, id);
        }

        /// <summary>Records SetTaskStatusAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetTaskStatusAsync(int eventId, int id, ChecklistStatusDTO input)
        {
            LastArgument = input;
            return Record(nameof(SetTaskStatusAsync), eventId, id);
        }

        /// <summary>Records SaveTaskOrderAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveTaskOrderAsync(int eventId, ChecklistOrderDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveTaskOrderAsync), eventId, 0);
        }

        /// <summary>Records DeleteTaskAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The task identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteTaskAsync(int eventId, int id)
        {
            return Record(nameof(DeleteTaskAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IContactService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeContactService: FakeTicketingService, IContactService
    {
        /// <summary>Records GetContactListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetContactListAsync(ContactQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetContactListAsync), 0, 0);
        }

        /// <summary>Records GetParishUserListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishUserListAsync(ContactQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetParishUserListAsync), 0, 0);
        }

        /// <summary>Records GetContactByIdAsync.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetContactByIdAsync(int id)
        {
            return Record(nameof(GetContactByIdAsync), 0, id);
        }

        /// <summary>Records AddContactAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddContactAsync(ContactDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddContactAsync), 0, 0);
        }

        /// <summary>Records UpdateContactAsync.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateContactAsync(int id, ContactDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateContactAsync), 0, id);
        }

        /// <summary>Records SetContactFavouriteAsync.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">The flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetContactFavouriteAsync(int id, bool isFavourite)
        {
            LastArgument = isFavourite;
            return Record(nameof(SetContactFavouriteAsync), 0, id);
        }

        /// <summary>Records SetUserFavouriteAsync.</summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">The flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetUserFavouriteAsync(int userId, bool isFavourite)
        {
            LastArgument = isFavourite;
            return Record(nameof(SetUserFavouriteAsync), 0, userId);
        }

        /// <summary>Records DeleteContactAsync.</summary>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteContactAsync(int id)
        {
            return Record(nameof(DeleteContactAsync), 0, id);
        }

        /// <summary>Records GetEventContactListAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventContactListAsync(int eventId)
        {
            return Record(nameof(GetEventContactListAsync), 0, eventId);
        }

        /// <summary>Records SaveEventContactsAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveEventContactsAsync(EventContactsDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveEventContactsAsync), 0, 0);
        }
    }

    /// <summary>
    /// Hand-written fake of ILiveStreamService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeLiveStreamService: FakeTicketingService, ILiveStreamService
    {
        /// <summary>Records GetLiveStreamListAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLiveStreamListAsync(int eventId)
        {
            return Record(nameof(GetLiveStreamListAsync), eventId, 0);
        }

        /// <summary>Records GetLiveStreamByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLiveStreamByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetLiveStreamByIdAsync), eventId, id);
        }

        /// <summary>Records GetMyLiveStreamsAsync.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyLiveStreamsAsync(int bookingId)
        {
            return Record(nameof(GetMyLiveStreamsAsync), 0, bookingId);
        }

        /// <summary>Records AddLiveStreamAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddLiveStreamAsync(int eventId, LiveStreamDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddLiveStreamAsync), eventId, 0);
        }

        /// <summary>Records UpdateLiveStreamAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateLiveStreamAsync(int eventId, int id, LiveStreamDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateLiveStreamAsync), eventId, id);
        }

        /// <summary>Records DeleteLiveStreamAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteLiveStreamAsync(int eventId, int id)
        {
            return Record(nameof(DeleteLiveStreamAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IBookingService for the ParticipantBookingController tests of phase 7: every method answers with the same configured ResultArgs and
    /// records its name.
    /// </summary>
    public sealed class FakeBookingService: FakeTicketingService, IBookingService
    {
        /// <summary>Records GetMyBookingListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyBookingListAsync(ParticipantPageQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetMyBookingListAsync), 0, 0);
        }

        /// <summary>Records GetMyBookingAsync.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyBookingAsync(int id)
        {
            return Record(nameof(GetMyBookingAsync), 0, id);
        }

        /// <summary>Records GetOrderListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrderListAsync(EventContentQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetOrderListAsync), 0, 0);
        }

        /// <summary>Records SaveBookingAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveBookingAsync(int eventId, BookingDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveBookingAsync), eventId, 0);
        }

        /// <summary>Records PayBookingAsync.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">The card.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PayBookingAsync(int id, CardPaymentDTO input)
        {
            LastArgument = input;
            return Record(nameof(PayBookingAsync), 0, id);
        }

        /// <summary>Records UpdateAttendeesAsync.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAttendeesAsync(int id, BookingAttendeesDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateAttendeesAsync), 0, id);
        }

        /// <summary>Records CancelOrderAsync.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelOrderAsync(int id)
        {
            return Record(nameof(CancelOrderAsync), 0, id);
        }
    }
}
