namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMeetingRepository: answers with the configured values, records the last ministry kind and the last input, counts the calls and can throw.
    /// </summary>
    public sealed class FakeMeetingRepository: IMeetingRepository
    {
        /// <summary>Gets or sets the meeting answered by GetMeetingByIdAsync.</summary>
        public MeetingResult? Meeting { get; set; }

        /// <summary>Gets or sets the options answered by GetMeetingOptionsAsync.</summary>
        public MeetingOptionsResult Options { get; set; } = new() { Ministry = new MeetingOwnerResult { Name = "Council", EstablishedOn = new DateTime(2000, 1, 1), IsActive = true } };

        /// <summary>Gets or sets the names answered by GetAttachmentFileAsync, or null for none.</summary>
        public MeetingAttachmentFileResult? AttachmentFile { get; set; }

        /// <summary>Gets or sets the stored names answered by GetFileNamesAsync.</summary>
        public List<string> FileNames { get; set; } = [];

        /// <summary>Gets or sets the value answered by AddMeetingAsync and AddAttachmentAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateMeetingAsync and DeleteMeetingAsync.</summary>
        public MeetingSaveStatus Status { get; set; } = MeetingSaveStatus.Done;

        /// <summary>Gets or sets the outcome answered by RemoveAttachmentAsync.</summary>
        public MeetingAttachmentRemoveResult Removed { get; set; } = new() { Result = 1, StoredFileName = "stored.pdf" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the ministry kind of the last call.</summary>
        public MinistryKind? LastKind { get; private set; }

        /// <summary>Gets the last input, query or key received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<MeetingSummaryResult>> GetMeetingListAsync(MinistryKind kind, MeetingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastKind = kind;
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<MeetingSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured meeting.</returns>
        public Task<MeetingResult?> GetMeetingByIdAsync(MinistryKind kind, int id)
        {
            Calls++;
            LastKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Meeting);
        }

        /// <summary>Returns the configured options.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured options.</returns>
        public Task<MeetingOptionsResult> GetMeetingOptionsAsync(MinistryKind kind, MeetingPersonQueryDTO query)
        {
            Calls++;
            LastKind = kind;
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Returns the configured attachment names.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="key">The key.</param>
        /// <returns>The configured names.</returns>
        public Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            Calls++;
            LastKind = kind;
            LastInput = key;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AttachmentFile);
        }

        /// <summary>Returns the configured stored names.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">Ignored.</param>
        /// <returns>The configured names.</returns>
        public Task<List<string>> GetFileNamesAsync(MinistryKind kind, int meetingId)
        {
            Calls++;
            LastKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileNames);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddMeetingAsync(MinistryKind kind, MeetingDTO input)
        {
            Calls++;
            LastKind = kind;
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="record">The attachment record.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentRecordDTO record)
        {
            Calls++;
            LastKind = kind;
            LastInput = record;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured status.</returns>
        public Task<MeetingSaveStatus> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input)
        {
            Calls++;
            LastKind = kind;
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<MeetingSaveStatus> DeleteMeetingAsync(MinistryKind kind, int id)
        {
            Calls++;
            LastKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured removal outcome.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="key">The key.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MeetingAttachmentRemoveResult> RemoveAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            Calls++;
            LastKind = kind;
            LastInput = key;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Removed);
        }
    }
}
