namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMeetingRepository: configured answers, a throw switch and a record of the calls, the ministry kind and the arguments.
    /// </summary>
    public sealed class FakeMeetingRepository: IMeetingRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<MeetingListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the meeting answered by GetByIdAsync.</summary>
        public MeetingResult? Meeting { get; set; } = new();

        /// <summary>Gets or sets the lists answered by GetOptionsAsync (a live ministry by default).</summary>
        public MeetingOptionsResult Options { get; set; } = new() { Ministry = new MeetingMinistryResult { Name = "Parish Council", EstablishedOn = new DateTime(2020, 1, 1), IsActive = true } };

        /// <summary>Gets or sets the file names answered by GetAttachmentFileAsync.</summary>
        public MeetingAttachmentFileResult? AttachmentFile { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, add attachment, update and delete methods.</summary>
        public MeetingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by RemoveAttachmentAsync.</summary>
        public MeetingAttachmentDeleteResult RemoveOutcome { get; set; } = new() { Result = 1, StoredFileName = "old.pdf" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the ministry kind of the last call.</summary>
        public MinistryKind? ReceivedKind { get; private set; }

        /// <summary>Gets the last argument received (the attachment identifier for the attachment read and removal).</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the meeting received by the last attachment read or removal, or null for the other methods.</summary>
        public int? ReceivedMeetingId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MeetingListResult>> GetListAsync(MinistryKind kind, MeetingQueryDTO query)
        {
            Record(nameof(GetListAsync), kind, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured meeting.</returns>
        public Task<MeetingResult?> GetByIdAsync(MinistryKind kind, int id)
        {
            Record(nameof(GetByIdAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Meeting);
        }

        /// <summary>Records the ministry and returns the configured lists.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="ministryId">The ministry.</param>
        /// <returns>The configured lists.</returns>
        public Task<MeetingOptionsResult> GetOptionsAsync(MinistryKind kind, int ministryId)
        {
            Record(nameof(GetOptionsAsync), kind, ministryId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the meeting and the attachment and returns the configured file names.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The configured file names.</returns>
        public Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(MinistryKind kind, int meetingId, int attachmentId)
        {
            Record(nameof(GetAttachmentFileAsync), kind, attachmentId, meetingId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AttachmentFile);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MeetingSaveResult> AddAsync(MinistryKind kind, MeetingDTO input)
        {
            Record(nameof(AddAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the attachment row and returns the configured outcome.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The meeting, the file names and the size.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MeetingSaveResult> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentSaveDTO input)
        {
            Record(nameof(AddAttachmentAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MeetingSaveResult> UpdateAsync(MinistryKind kind, MeetingUpdateDTO input)
        {
            Record(nameof(UpdateAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MeetingSaveResult> DeleteAsync(MinistryKind kind, int id)
        {
            Record(nameof(DeleteAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the meeting and the attachment and returns the configured removal outcome.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MeetingAttachmentDeleteResult> RemoveAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId)
        {
            Record(nameof(RemoveAttachmentAsync), kind, attachmentId, meetingId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(RemoveOutcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="meetingId">The meeting of an attachment read or removal, or null.</param>
        public void Record(string name, MinistryKind kind, object? argument, int? meetingId = null)
        {
            Calls.Add(name);
            ReceivedKind = kind;
            ReceivedArgument = argument;
            ReceivedMeetingId = meetingId;
        }
    }

    /// <summary>
    /// Hand-written ILogger that keeps every entry written through it: the level, the message template (the event name AppLogger gives) and the exception.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class RecordingLogger<T>: ILogger<T>
    {
        /// <summary>Gets the entries written, in order.</summary>
        public List<(LogLevel Level, string? Template, Exception? Exception)> Entries { get; } = [];

        /// <summary>Starts no scope.</summary>
        /// <typeparam name="TState">The scope state type.</typeparam>
        /// <param name="state">The scope state.</param>
        /// <returns>Null: scopes are not recorded.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>Every level is enabled.</summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Records an entry.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event; AppLogger names it with the message template.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, eventId.Name, exception));
        }
    }
}
