namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMyMinistryRepository: configured answers, a throw switch and a record of the calls and the arguments.
    /// </summary>
    public sealed class FakeMyMinistryRepository: IMyMinistryRepository
    {
        /// <summary>Gets or sets the cards answered by GetListAsync.</summary>
        public List<MyMinistryCardResult> Cards { get; set; } = [new MyMinistryCardResult { Id = 3, Kind = 2, Name = "Parish Council", MyRoles = "Secretary", MemberCount = 9 }];

        /// <summary>Gets or sets the ministry answered by GetByIdAsync.</summary>
        public MyMinistryResult? Ministry { get; set; } = new() { Id = 3, Kind = 2, Name = "Parish Council", EstablishedOn = new DateTime(2020, 1, 1), IsActive = true };

        /// <summary>Gets or sets the page answered by GetActivitiesAsync.</summary>
        public PagedResult<MyMinistryActivityResult> Activities { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetMeetingsAsync.</summary>
        public PagedResult<MeetingBaseResult> Meetings { get; set; } = new();

        /// <summary>Gets or sets the meeting answered by GetMeetingAsync.</summary>
        public MeetingResult? Meeting { get; set; } = new();

        /// <summary>Gets or sets the file names answered by GetAttachmentFileAsync.</summary>
        public MeetingAttachmentFileResult? AttachmentFile { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the meeting for the meeting read, the attachment for the attachment read), or null for the list.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the ministry received by the last meeting or attachment read, or null for the other methods.</summary>
        public int? ReceivedMinistryId { get; private set; }

        /// <summary>Gets the meeting received by the last attachment read, or null for the other methods.</summary>
        public int? ReceivedMeetingId { get; private set; }

        /// <summary>Records the call and returns the configured cards.</summary>
        /// <returns>The configured cards.</returns>
        public Task<List<MyMinistryCardResult>> GetListAsync()
        {
            Record(nameof(GetListAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Cards);
        }

        /// <summary>Records the identifier and returns the configured ministry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured ministry.</returns>
        public Task<MyMinistryResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Ministry);
        }

        /// <summary>Records the query and returns the configured page of activities.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MyMinistryActivityResult>> GetActivitiesAsync(MyMinistryQueryDTO query)
        {
            Record(nameof(GetActivitiesAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Activities);
        }

        /// <summary>Records the query and returns the configured page of meetings.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MeetingBaseResult>> GetMeetingsAsync(MyMinistryQueryDTO query)
        {
            Record(nameof(GetMeetingsAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Meetings);
        }

        /// <summary>Records the ministry and the meeting and returns the configured meeting.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <returns>The configured meeting.</returns>
        public Task<MeetingResult?> GetMeetingAsync(int ministryId, int meetingId)
        {
            Record(nameof(GetMeetingAsync), meetingId, ministryId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Meeting);
        }

        /// <summary>Records the ministry, the meeting and the attachment and returns the configured file names.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The configured file names.</returns>
        public Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(int ministryId, int meetingId, int attachmentId)
        {
            Record(nameof(GetAttachmentFileAsync), attachmentId, ministryId, meetingId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AttachmentFile);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="ministryId">The ministry of a meeting or attachment read, or null.</param>
        /// <param name="meetingId">The meeting of an attachment read, or null.</param>
        public void Record(string name, object? argument, int? ministryId = null, int? meetingId = null)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            ReceivedMinistryId = ministryId;
            ReceivedMeetingId = meetingId;
        }
    }
}
