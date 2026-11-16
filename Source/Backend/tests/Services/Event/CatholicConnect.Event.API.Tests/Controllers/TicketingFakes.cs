namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// The calls a fake service of phase 4 records: the configured answer, the method names, and the last body, event and row identifier received.
    /// </summary>
    public abstract class FakeTicketingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets or sets the last body or query received.</summary>
        public object? LastArgument { get; protected set; }

        /// <summary>Gets or sets the last event identifier received.</summary>
        public int LastEventId { get; protected set; }

        /// <summary>Gets or sets the last row identifier received.</summary>
        public int LastId { get; protected set; }

        /// <summary>Records a call and answers the configured result.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="eventId">The event identifier, or 0.</param>
        /// <param name="id">The row identifier, or 0.</param>
        /// <returns>The configured answer.</returns>
        protected Task<ResultArgs> Record(string name, int eventId, int id)
        {
            Calls.Add(name);
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ITicketService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeTicketService: FakeTicketingService, ITicketService
    {
        /// <summary>Records GetTicketListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTicketListAsync(EventContentQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetTicketListAsync), 0, 0);
        }

        /// <summary>Records GetTicketByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTicketByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetTicketByIdAsync), eventId, id);
        }

        /// <summary>Records GetTicketTypesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTicketTypesAsync()
        {
            return Record(nameof(GetTicketTypesAsync), 0, 0);
        }

        /// <summary>Records AddTicketAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddTicketAsync(int eventId, TicketDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddTicketAsync), eventId, 0);
        }

        /// <summary>Records UpdateTicketAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateTicketAsync(int eventId, int id, TicketDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateTicketAsync), eventId, id);
        }

        /// <summary>Records DeleteTicketAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteTicketAsync(int eventId, int id)
        {
            return Record(nameof(DeleteTicketAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IDiscountService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeDiscountService: FakeTicketingService, IDiscountService
    {
        /// <summary>Records GetDiscountListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDiscountListAsync(EventContentQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetDiscountListAsync), 0, 0);
        }

        /// <summary>Records GetDiscountByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDiscountByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetDiscountByIdAsync), eventId, id);
        }

        /// <summary>Records GetTicketOptionsAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTicketOptionsAsync(int eventId)
        {
            return Record(nameof(GetTicketOptionsAsync), eventId, 0);
        }

        /// <summary>Records GetPricePreviewAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPricePreviewAsync(PricePreviewQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetPricePreviewAsync), 0, 0);
        }

        /// <summary>Records AddDiscountAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddDiscountAsync(int eventId, DiscountDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddDiscountAsync), eventId, 0);
        }

        /// <summary>Records UpdateDiscountAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateDiscountAsync(int eventId, int id, DiscountDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateDiscountAsync), eventId, id);
        }

        /// <summary>Records DeleteDiscountAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteDiscountAsync(int eventId, int id)
        {
            return Record(nameof(DeleteDiscountAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IRegistrationService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeRegistrationService: FakeTicketingService, IRegistrationService
    {
        /// <summary>Records GetRegistrationSettingAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRegistrationSettingAsync(int eventId)
        {
            return Record(nameof(GetRegistrationSettingAsync), eventId, 0);
        }

        /// <summary>Records GetRegistrationFormAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRegistrationFormAsync(int eventId)
        {
            return Record(nameof(GetRegistrationFormAsync), eventId, 0);
        }

        /// <summary>Records SaveRegistrationSettingAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveRegistrationSettingAsync(int eventId, RegistrationSettingDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveRegistrationSettingAsync), eventId, 0);
        }

        /// <summary>Records SaveRegistrationFormAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveRegistrationFormAsync(int eventId, RegistrationFormDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveRegistrationFormAsync), eventId, 0);
        }

        /// <summary>Records DeleteRegistrationQuestionAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteRegistrationQuestionAsync(int eventId, int id)
        {
            return Record(nameof(DeleteRegistrationQuestionAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IInvitationService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeInvitationService: FakeTicketingService, IInvitationService
    {
        /// <summary>Records GetInvitationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInvitationListAsync(EventContentQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetInvitationListAsync), 0, 0);
        }

        /// <summary>Records GetShareLinksAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetShareLinksAsync(int eventId)
        {
            return Record(nameof(GetShareLinksAsync), eventId, 0);
        }

        /// <summary>Records SendInvitationAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendInvitationAsync(int eventId, InvitationDTO input)
        {
            LastArgument = input;
            return Record(nameof(SendInvitationAsync), eventId, 0);
        }
    }
}
