namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IParticipantAccountService: every method answers with the same configured ResultArgs and records its name and body.
    /// </summary>
    public sealed class FakeParticipantAccountService: FakeTicketingService, IParticipantAccountService
    {
        /// <summary>Records GetProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileAsync()
        {
            return Record(nameof(GetProfileAsync), 0, 0);
        }

        /// <summary>Records GetCaptchaAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCaptchaAsync()
        {
            return Record(nameof(GetCaptchaAsync), 0, 0);
        }

        /// <summary>Records SignUpAsync.</summary>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignUpAsync(ParticipantSignUpDTO input)
        {
            LastArgument = input;
            return Record(nameof(SignUpAsync), 0, 0);
        }

        /// <summary>Records SignInAsync.</summary>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            LastArgument = input;
            return Record(nameof(SignInAsync), 0, 0);
        }

        /// <summary>Records ChangePasswordAsync.</summary>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            LastArgument = input;
            return Record(nameof(ChangePasswordAsync), 0, 0);
        }

        /// <summary>Records SendVerificationCodeAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendVerificationCodeAsync()
        {
            return Record(nameof(SendVerificationCodeAsync), 0, 0);
        }

        /// <summary>Records VerifyEmailAsync.</summary>
        /// <param name="input">The code.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> VerifyEmailAsync(VerifyEmailDTO input)
        {
            LastArgument = input;
            return Record(nameof(VerifyEmailAsync), 0, 0);
        }
    }

    /// <summary>
    /// Hand-written fake of IParticipantNotificationService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeParticipantNotificationService: FakeTicketingService, IParticipantNotificationService
    {
        /// <summary>Records GetNotificationListAsync.</summary>
        /// <param name="query">The page.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNotificationListAsync(ParticipantPageQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetNotificationListAsync), 0, 0);
        }

        /// <summary>Records GetNotificationSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNotificationSummaryAsync()
        {
            return Record(nameof(GetNotificationSummaryAsync), 0, 0);
        }

        /// <summary>Records MarkNotificationReadAsync.</summary>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkNotificationReadAsync(int id)
        {
            return Record(nameof(MarkNotificationReadAsync), 0, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IPublicEventService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakePublicEventService: FakeTicketingService, IPublicEventService
    {
        /// <summary>Gets the last kind of image received.</summary>
        public PublicFileKind? LastKind { get; private set; }

        /// <summary>Records GetEventListAsync.</summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventListAsync(PublicEventQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetEventListAsync), 0, 0);
        }

        /// <summary>Records GetEventAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventAsync(int eventId)
        {
            return Record(nameof(GetEventAsync), eventId, 0);
        }

        /// <summary>Records ResolveLinkAsync.</summary>
        /// <param name="token">The encrypted token of the link.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResolveLinkAsync(string token)
        {
            LastArgument = token;
            return Record(nameof(ResolveLinkAsync), 0, 0);
        }

        /// <summary>Records GetEventContactsAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventContactsAsync(int eventId)
        {
            return Record(nameof(GetEventContactsAsync), eventId, 0);
        }

        /// <summary>Records GetTicketsAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTicketsAsync(int eventId)
        {
            return Record(nameof(GetTicketsAsync), eventId, 0);
        }

        /// <summary>Records GetPricePreviewAsync.</summary>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPricePreviewAsync(PricePreviewQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetPricePreviewAsync), 0, 0);
        }

        /// <summary>Records GetRegistrationFormAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRegistrationFormAsync(int eventId)
        {
            return Record(nameof(GetRegistrationFormAsync), eventId, 0);
        }

        /// <summary>Records GetEventFileAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image.</param>
        /// <param name="id">The image, speaker, sponsor or photo identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventFileAsync(int eventId, PublicFileKind kind, int id)
        {
            LastKind = kind;
            return Record(nameof(GetEventFileAsync), eventId, id);
        }

        /// <summary>Records DonateAsync.</summary>
        /// <param name="input">The pledge.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DonateAsync(PledgeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastArgument = input;
            return Record(nameof(DonateAsync), input.EventId, 0);
        }

        /// <summary>Records GetCountryListAsync.</summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetCountryListAsync), 0, 0);
        }

        /// <summary>Records GetStateListAsync.</summary>
        /// <param name="query">The country, the paging and the search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStateListAsync(StateQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetStateListAsync), 0, 0);
        }
    }
}
