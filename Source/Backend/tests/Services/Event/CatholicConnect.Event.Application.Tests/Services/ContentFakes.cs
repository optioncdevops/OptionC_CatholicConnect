namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISpeakerRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSpeakerRepository: ISpeakerRepository
    {
        /// <summary>Gets or sets the page answered by GetSpeakerListAsync (null: the event is not of the parish).</summary>
        public EventContentPage<SpeakerResult>? Page { get; set; } = new();

        /// <summary>Gets or sets the speaker answered by GetSpeakerByIdAsync.</summary>
        public SpeakerResult? Row { get; set; }

        /// <summary>Gets or sets the page answered by GetExistingUserListAsync.</summary>
        public PagedResult<SpeakerUserResult> Users { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write and logo methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the file names passed to SetSpeakerLogoAsync, in order.</summary>
        public List<string?> FileNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last speaker identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<EventContentPage<SpeakerResult>?> GetSpeakerListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetSpeakerListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured speaker.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured speaker.</returns>
        public Task<SpeakerResult?> GetSpeakerByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetSpeakerByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the query and returns the configured users.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SpeakerUserResult>> GetExistingUserListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetExistingUserListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Users);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> GetSpeakerLogoFileNameAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetSpeakerLogoFileNameAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddSpeakerAsync(int eventId, SpeakerDTO input)
        {
            CallNames.Add(nameof(AddSpeakerAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateSpeakerAsync(int eventId, int id, SpeakerDTO input)
        {
            CallNames.Add(nameof(UpdateSpeakerAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetSpeakerLogoAsync(int eventId, int id, string? fileName)
        {
            CallNames.Add(nameof(SetSpeakerLogoAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            FileNames.Add(fileName);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteSpeakerAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteSpeakerAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ISponsorRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSponsorRepository: ISponsorRepository
    {
        /// <summary>Gets or sets the page answered by GetSponsorListAsync (null: the event is not of the parish).</summary>
        public EventContentPage<SponsorResult>? Page { get; set; } = new();

        /// <summary>Gets or sets the sponsor answered by GetSponsorByIdAsync.</summary>
        public SponsorResult? Row { get; set; }

        /// <summary>Gets or sets the outcome answered by the write and logo methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the file names passed to SetSponsorLogoAsync, in order.</summary>
        public List<string?> FileNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last sponsor identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<EventContentPage<SponsorResult>?> GetSponsorListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetSponsorListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Gets or sets the sponsorship types GetSponsorshipTypesAsync answers.</summary>
        public List<EventLookupResult> Types { get; set; } = [];

        /// <summary>Records the event and returns the configured sponsorship types.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured types.</returns>
        public Task<List<EventLookupResult>> GetSponsorshipTypesAsync(int eventId)
        {
            CallNames.Add(nameof(GetSponsorshipTypesAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Types);
        }

        /// <summary>Records the identifiers and returns the configured sponsor.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured sponsor.</returns>
        public Task<SponsorResult?> GetSponsorByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetSponsorByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> GetSponsorLogoFileNameAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetSponsorLogoFileNameAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddSponsorAsync(int eventId, SponsorDTO input)
        {
            CallNames.Add(nameof(AddSponsorAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateSponsorAsync(int eventId, int id, SponsorDTO input)
        {
            CallNames.Add(nameof(UpdateSponsorAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetSponsorLogoAsync(int eventId, int id, string? fileName)
        {
            CallNames.Add(nameof(SetSponsorLogoAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            FileNames.Add(fileName);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteSponsorAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteSponsorAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IPhotoGalleryRepository: answers with the outcomes a test sets (the add outcomes in order, the last one repeats) and records what it was asked.
    /// </summary>
    public sealed class FakePhotoGalleryRepository: IPhotoGalleryRepository
    {
        private int _next;

        /// <summary>Gets or sets the page answered by GetPhotoListAsync (null: the event is not of the parish).</summary>
        public EventContentPage<EventPhotoResult>? Page { get; set; } = new();

        /// <summary>Gets the outcomes answered by AddPhotoAsync, in order; the last one repeats.</summary>
        public List<ContentSaveResult> AddOutcomes { get; } = [new() { Result = 1 }];

        /// <summary>Gets or sets the outcome answered by the get-file and delete methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the file names passed to AddPhotoAsync, in order.</summary>
        public List<string> FileNames { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public EventContentQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last photo identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<EventContentPage<EventPhotoResult>?> GetPhotoListAsync(EventContentQueryDTO query)
        {
            CallNames.Add(nameof(GetPhotoListAsync));
            ReceivedQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> GetPhotoFileNameAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetPhotoFileNameAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the file name and returns the next configured add outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name.</param>
        /// <returns>The next configured outcome.</returns>
        public Task<ContentSaveResult> AddPhotoAsync(int eventId, string fileName)
        {
            CallNames.Add(nameof(AddPhotoAsync));
            ReceivedEventId = eventId;
            FileNames.Add(fileName);
            var outcome = AddOutcomes[Math.Min(_next++, AddOutcomes.Count - 1)];
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeletePhotoAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeletePhotoAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
