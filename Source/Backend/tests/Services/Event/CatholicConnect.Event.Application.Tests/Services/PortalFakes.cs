namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPublicEventRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakePublicEventRepository: IPublicEventRepository
    {
        /// <summary>Gets or sets the page answered by GetEventListAsync.</summary>
        public PagedResult<PublicEventListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the event answered by GetEventAsync (null: not public).</summary>
        public PublicEventResult? Event { get; set; } = new() { Id = 5, Name = "Feast" };

        /// <summary>Gets or sets the tickets answered by GetTicketsAsync (null: not public).</summary>
        public PublicTicketPage? Tickets { get; set; } = new() { EventName = "Feast" };

        /// <summary>Gets or sets the preview answered by GetPricePreviewAsync.</summary>
        public PricePreviewResult Preview { get; set; } = new() { Result = 1, TotalAmount = 30 };

        /// <summary>Gets or sets the form answered by GetRegistrationFormAsync (null: not public).</summary>
        public PublicRegistrationFormResult? Form { get; set; } = new() { EventName = "Feast" };

        /// <summary>Gets or sets the file name answered by GetFileNameAsync (null: no such public image).</summary>
        public string? FileName { get; set; } = "a.png";

        /// <summary>Gets or sets the contacts answered by GetEventContactsAsync (null: not public).</summary>
        public List<PublicContactResult>? EventContacts { get; set; } = [new() { FirstName = "Ann", JobTitle = "Chef", Company = "Acme", Email = "ann@example.com", Phone = "9876543210" }];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the kind passed to the last GetFileNameAsync call.</summary>
        public PublicFileKind? ReceivedKind { get; private set; }

        /// <summary>Records the call and returns the configured contacts.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured contacts.</returns>
        public Task<List<PublicContactResult>?> GetEventContactsAsync(int eventId)
        {
            CallNames.Add(nameof(GetEventContactsAsync));
            ReceivedArgument = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(EventContacts);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PublicEventListResult>> GetEventListAsync(PublicEventQueryDTO query)
        {
            CallNames.Add(nameof(GetEventListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured event.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured event.</returns>
        public Task<PublicEventResult?> GetEventAsync(int eventId)
        {
            CallNames.Add(nameof(GetEventAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Event);
        }

        /// <summary>Records the call and returns the configured tickets.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured tickets.</returns>
        public Task<PublicTicketPage?> GetTicketsAsync(int eventId)
        {
            CallNames.Add(nameof(GetTicketsAsync));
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

        /// <summary>Records the call and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<PublicRegistrationFormResult?> GetRegistrationFormAsync(int eventId)
        {
            CallNames.Add(nameof(GetRegistrationFormAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the kind and returns the configured file name.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image.</param>
        /// <param name="id">The row identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetFileNameAsync(int eventId, PublicFileKind kind, int id)
        {
            CallNames.Add(nameof(GetFileNameAsync));
            ReceivedKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileName);
        }

        /// <summary>Gets or sets the outcome answered by AddPledgeAsync.</summary>
        public ContentSaveResult PledgeOutcome { get; set; } = new() { Result = 7 };

        /// <summary>Records the pledge and returns the configured outcome.</summary>
        /// <param name="input">The pledge.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddPledgeAsync(PledgeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            CallNames.Add(nameof(AddPledgeAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PledgeOutcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IParticipantRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeParticipantRepository: IParticipantRepository
    {
        /// <summary>Gets or sets the row answered by GetSignInAsync (null: unknown e-mail).</summary>
        public ParticipantSignInRow? SignInRow { get; set; } = new() { Id = 4, Email = "ann@x.org", FirstName = "Ann", LastName = "Lee", IsActive = true, PasswordMatches = true };

        /// <summary>Gets or sets the profile answered by GetProfileAsync (null: no active account).</summary>
        public ParticipantProfileResult? Profile { get; set; } = new() { Id = 4, Email = "ann@x.org", FirstName = "Ann <b>", LastName = "Lee" };

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 4 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last code received by SaveCodeAsync or VerifyCodeAsync.</summary>
        public string? ReceivedCode { get; private set; }

        /// <summary>Records the body and returns the configured row.</summary>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>The configured row.</returns>
        public Task<ParticipantSignInRow?> GetSignInAsync(SignInDTO input)
        {
            CallNames.Add(nameof(GetSignInAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(SignInRow);
        }

        /// <summary>Records the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<ParticipantProfileResult?> GetProfileAsync()
        {
            CallNames.Add(nameof(GetProfileAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> AddParticipantAsync(ParticipantSignUpDTO input)
        {
            CallNames.Add(nameof(AddParticipantAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The passwords.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> ChangePasswordAsync(ChangePasswordDTO input)
        {
            CallNames.Add(nameof(ChangePasswordAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the code and returns the configured outcome.</summary>
        /// <param name="code">The code.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> SaveCodeAsync(string code)
        {
            CallNames.Add(nameof(SaveCodeAsync));
            ReceivedCode = code;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the code and returns the configured outcome.</summary>
        /// <param name="code">The code.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> VerifyCodeAsync(string code)
        {
            CallNames.Add(nameof(VerifyCodeAsync));
            ReceivedCode = code;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IParticipantNotificationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeParticipantNotificationRepository: IParticipantNotificationRepository
    {
        /// <summary>Gets or sets the page answered by GetNotificationListAsync.</summary>
        public PagedResult<ParticipantNotificationResult> Page { get; set; } = new();

        /// <summary>Gets or sets the summary answered by GetNotificationSummaryAsync.</summary>
        public NotificationSummaryResult Summary { get; set; } = new() { UnreadCount = 2 };

        /// <summary>Gets or sets the outcome answered by MarkNotificationReadAsync.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last notification identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the call and returns the configured page.</summary>
        /// <param name="query">The page.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ParticipantNotificationResult>> GetNotificationListAsync(ParticipantPageQueryDTO query)
        {
            CallNames.Add(nameof(GetNotificationListAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured summary.</summary>
        /// <returns>The configured summary.</returns>
        public Task<NotificationSummaryResult> GetNotificationSummaryAsync()
        {
            CallNames.Add(nameof(GetNotificationSummaryAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> MarkNotificationReadAsync(int id)
        {
            CallNames.Add(nameof(MarkNotificationReadAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IBookingRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeBookingRepository: IBookingRepository
    {
        /// <summary>Gets or sets the page answered by GetMyBookingListAsync.</summary>
        public PagedResult<MyBookingResult> Page { get; set; } = new();

        /// <summary>Gets or sets the booking answered by GetMyBookingAsync (null: not the participant's).</summary>
        public BookingDetailResult? Booking { get; set; } = new() { Id = 11, BookingCode = "BK0123456789", EventName = "Feast <i>", Status = 1, TotalAmount = 75, ParticipantEmail = "ann@x.org", ParticipantFirstName = "Ann" };

        /// <summary>Gets or sets the page answered by GetOrderListAsync (null: the event is not of the parish).</summary>
        public OrderPage? Orders { get; set; } = new() { EventName = "Feast" };

        /// <summary>Gets or sets the outcome answered by AddBookingAsync and UpdateAttendeesAsync.</summary>
        public TicketingSaveResult Outcome { get; set; } = new() { Result = 11 };

        /// <summary>Gets or sets a value indicating whether HasUnpayableTicketAsync answers that a paid ticket cannot be paid online.</summary>
        public bool Unpayable { get; set; }

        /// <summary>Gets or sets the row answered by StartPaymentAsync.</summary>
        public PaymentStartResult PaymentStart { get; set; } = new() { Result = 5, Amount = 75, OrgId = 3, BookingCode = "BK0123456789" };

        /// <summary>Gets or sets the row answered by CompletePaymentAsync.</summary>
        public PaymentCompleteResult PaymentComplete { get; set; } = new() { Result = 1, BookingId = 11 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event or booking identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the call and returns the configured page.</summary>
        /// <param name="query">The page.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MyBookingResult>> GetMyBookingListAsync(ParticipantPageQueryDTO query)
        {
            CallNames.Add(nameof(GetMyBookingListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured booking.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The configured booking.</returns>
        public Task<BookingDetailResult?> GetMyBookingAsync(int id)
        {
            CallNames.Add(nameof(GetMyBookingAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Booking);
        }

        /// <summary>Records the query and returns the configured orders.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured orders.</returns>
        public Task<OrderPage?> GetOrderListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetOrderListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Orders);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> AddBookingAsync(int eventId, BookingDTO input)
        {
            CallNames.Add(nameof(AddBookingAsync));
            ReceivedId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured answer.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> HasUnpayableTicketAsync(int eventId, BookingDTO input)
        {
            CallNames.Add(nameof(HasUnpayableTicketAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Unpayable);
        }

        /// <summary>Records the booking and returns the configured start row.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The configured start row.</returns>
        public Task<PaymentStartResult> StartPaymentAsync(int bookingId)
        {
            CallNames.Add(nameof(StartPaymentAsync));
            ReceivedId = bookingId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PaymentStart);
        }

        /// <summary>Records the body and returns the configured outcome row.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome row.</returns>
        public Task<PaymentCompleteResult> CompletePaymentAsync(PaymentReturnDTO input)
        {
            CallNames.Add(nameof(CompletePaymentAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PaymentComplete);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> UpdateAttendeesAsync(int id, BookingAttendeesDTO input)
        {
            CallNames.Add(nameof(UpdateAttendeesAsync));
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the booking and returns the configured outcome.</summary>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> CancelOrderAsync(int id)
        {
            CallNames.Add(nameof(CancelOrderAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IParticipantTokenGenerator: a fixed token, recording the participant it signed.
    /// </summary>
    public sealed class FakeParticipantTokenGenerator: IParticipantTokenGenerator
    {
        /// <summary>Gets the participant of the last token.</summary>
        public ParticipantAccountResult? Signed { get; private set; }

        /// <summary>Returns a fixed token.</summary>
        /// <param name="participant">The participant to sign.</param>
        /// <returns>The fixed token.</returns>
        public TokenResult CreateToken(ParticipantAccountResult participant)
        {
            Signed = participant;
            return new TokenResult { Token = "participant-token", ExpiresAt = DateTime.UnixEpoch };
        }
    }

    /// <summary>
    /// Hand-written fake of IPaymentGateway: configured or not, answering a fixed charge outcome or throwing like a provider that is down.
    /// </summary>
    public sealed class FakePaymentGateway: IPaymentGateway
    {
        /// <summary>Gets or sets a value indicating whether a provider is set up.</summary>
        public bool IsConfigured { get; set; }

        /// <summary>Gets or sets the outcome answered by ChargeCardAsync.</summary>
        public CardChargeResult Result { get; set; } = new() { Status = CardChargeStatus.Approved, ProviderReference = "R-1" };

        /// <summary>Gets or sets the exception thrown by ChargeCardAsync, or null.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets the charge of the last call.</summary>
        public CardChargeDTO? Asked { get; private set; }

        /// <summary>Records the charge and returns the configured outcome or throws the configured exception.</summary>
        /// <param name="charge">The charge.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CardChargeResult> ChargeCardAsync(CardChargeDTO charge, CancellationToken cancellationToken = default)
        {
            Asked = charge;
            return Failure is null ? Task.FromResult(Result) : throw Failure;
        }
    }
}
