namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ITicketRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeTicketRepository: ITicketRepository
    {
        /// <summary>Gets or sets the page answered by GetTicketListAsync (null: the event is not of the parish).</summary>
        public TicketPage? Page { get; set; } = new();

        /// <summary>Gets or sets the ticket answered by GetTicketByIdAsync.</summary>
        public TicketResult? Row { get; set; }

        /// <summary>Gets or sets the ticket types answered by GetTicketTypesAsync.</summary>
        public List<EventLookupResult> Types { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last ticket identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<TicketPage?> GetTicketListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetTicketListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured ticket.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The configured ticket.</returns>
        public Task<TicketResult?> GetTicketByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetTicketByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the call and returns the configured ticket types.</summary>
        /// <returns>The configured ticket types.</returns>
        public Task<List<EventLookupResult>> GetTicketTypesAsync()
        {
            CallNames.Add(nameof(GetTicketTypesAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Types);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> AddTicketAsync(int eventId, TicketDTO input)
        {
            CallNames.Add(nameof(AddTicketAsync));
            (ReceivedEventId, ReceivedArgument) = (eventId, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> UpdateTicketAsync(int eventId, int id, TicketDTO input)
        {
            CallNames.Add(nameof(UpdateTicketAsync));
            (ReceivedEventId, ReceivedId, ReceivedArgument) = (eventId, id, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> DeleteTicketAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteTicketAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IDiscountRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeDiscountRepository: IDiscountRepository
    {
        /// <summary>Gets or sets the page answered by GetDiscountListAsync (null: the event is not of the parish).</summary>
        public EventContentPage<DiscountResult>? Page { get; set; } = new();

        /// <summary>Gets or sets the discount answered by GetDiscountByIdAsync.</summary>
        public DiscountResult? Row { get; set; }

        /// <summary>Gets or sets the tickets answered by GetTicketOptionsAsync.</summary>
        public List<TicketOptionResult> Tickets { get; set; } = [];

        /// <summary>Gets or sets the preview answered by GetPricePreviewAsync.</summary>
        public PricePreviewResult Preview { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last discount identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<EventContentPage<DiscountResult>?> GetDiscountListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetDiscountListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured discount.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The configured discount.</returns>
        public Task<DiscountResult?> GetDiscountByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetDiscountByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the event and returns the configured tickets.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured tickets.</returns>
        public Task<List<TicketOptionResult>> GetTicketOptionsAsync(int eventId)
        {
            CallNames.Add(nameof(GetTicketOptionsAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Tickets);
        }

        /// <summary>Records the query and returns the configured preview.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured preview.</returns>
        public Task<PricePreviewResult> GetPricePreviewAsync(PricePreviewQueryDTO query)
        {
            CallNames.Add(nameof(GetPricePreviewAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Preview);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> AddDiscountAsync(int eventId, DiscountDTO input)
        {
            CallNames.Add(nameof(AddDiscountAsync));
            (ReceivedEventId, ReceivedArgument) = (eventId, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> UpdateDiscountAsync(int eventId, int id, DiscountDTO input)
        {
            CallNames.Add(nameof(UpdateDiscountAsync));
            (ReceivedEventId, ReceivedId, ReceivedArgument) = (eventId, id, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> DeleteDiscountAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteDiscountAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IRegistrationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeRegistrationRepository: IRegistrationRepository
    {
        /// <summary>Gets or sets the settings answered by GetRegistrationSettingAsync (null: the event is not of the parish).</summary>
        public RegistrationSettingResult? Settings { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetRegistrationFormAsync (null: the event is not of the parish).</summary>
        public RegistrationFormResult? Form { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last question identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the event and returns the configured settings.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured settings.</returns>
        public Task<RegistrationSettingResult?> GetRegistrationSettingAsync(int eventId)
        {
            CallNames.Add(nameof(GetRegistrationSettingAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Settings);
        }

        /// <summary>Records the event and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<RegistrationFormResult?> GetRegistrationFormAsync(int eventId)
        {
            CallNames.Add(nameof(GetRegistrationFormAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> SaveRegistrationSettingAsync(int eventId, RegistrationSettingDTO input)
        {
            CallNames.Add(nameof(SaveRegistrationSettingAsync));
            (ReceivedEventId, ReceivedArgument) = (eventId, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> SaveRegistrationFormAsync(int eventId, RegistrationFormDTO input)
        {
            CallNames.Add(nameof(SaveRegistrationFormAsync));
            (ReceivedEventId, ReceivedArgument) = (eventId, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> DeleteRegistrationQuestionAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteRegistrationQuestionAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IInvitationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeInvitationRepository: IInvitationRepository
    {
        /// <summary>Gets or sets the page answered by GetInvitationListAsync (null: the event is not of the parish).</summary>
        public EventContentPage<InvitationResult>? Page { get; set; } = new();

        /// <summary>Gets or sets the header answered by GetShareHeaderAsync (null: the event is not of the parish).</summary>
        public EventHeaderResult? Header { get; set; } = new() { EventName = "Parish Feast" };

        /// <summary>Gets or sets the outcome answered by AddInvitationAsync.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 9 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the e-mail addresses passed to MarkInvitationSentAsync.</summary>
        public List<string> Marked { get; } = [];

        /// <summary>Gets the invitation passed to MarkInvitationSentAsync.</summary>
        public int MarkedInvitationId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<EventContentPage<InvitationResult>?> GetInvitationListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetInvitationListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured header.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured header.</returns>
        public Task<EventHeaderResult?> GetShareHeaderAsync(int eventId)
        {
            CallNames.Add(nameof(GetShareHeaderAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Header);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> AddInvitationAsync(int eventId, InvitationDTO input)
        {
            CallNames.Add(nameof(AddInvitationAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the sent addresses and answers their count.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="invitationId">The invitation identifier.</param>
        /// <param name="emails">The addresses.</param>
        /// <returns>The number of addresses.</returns>
        public Task<TicketingSaveResult> MarkInvitationSentAsync(int eventId, int invitationId, List<string> emails)
        {
            ArgumentNullException.ThrowIfNull(emails);
            CallNames.Add(nameof(MarkInvitationSentAsync));
            MarkedInvitationId = invitationId;
            Marked.AddRange(emails);
            return Task.FromResult(new TicketingSaveResult { Result = emails.Count });
        }
    }

    /// <summary>
    /// Hand-written fake of ISmtpMailService: "sends" to the addresses a test allows and records every address it was asked to send to.
    /// </summary>
    public sealed class FakeMailService: ISmtpMailService
    {
        /// <summary>Gets the addresses the fake sends to (every other address answers false, as when sending is off).</summary>
        public HashSet<string> Accepts { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets the addresses the service asked to send to, in order.</summary>
        public List<string> Asked { get; } = [];

        /// <summary>Gets the last body sent.</summary>
        public string LastBody { get; private set; } = string.Empty;

        /// <summary>Returns the body unchanged (the branded shell is not part of these tests).</summary>
        /// <param name="mailContent">The body.</param>
        /// <returns>The same body.</returns>
        public string FormatMailContent(string mailContent)
        {
            return mailContent;
        }

        /// <summary>Records the address and answers whether it is accepted.</summary>
        /// <param name="mailSubject">The subject.</param>
        /// <param name="mailContent">The body.</param>
        /// <param name="toAddress">The address.</param>
        /// <param name="cCAddress">Not used.</param>
        /// <param name="attachmentFile">Not used.</param>
        /// <param name="bCCAddress">Not used.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>True when the address is accepted.</returns>
        public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            Asked.Add(toAddress);
            LastBody = mailContent;
            return Task.FromResult(Accepts.Contains(toAddress));
        }
    }
}
