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

        /// <summary>Gets or sets the edit right answered by GetEditRightAsync (an office bearer of council 3 by default), or null for no right.</summary>
        public MyMinistryEditRightResult? EditRight { get; set; } = new() { MinistryId = 3, Kind = (byte)MinistryKind.Council };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the member row received by the last edit right read, or null.</summary>
        public int? ReceivedMinistryMemberId { get; private set; }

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

        /// <summary>Records the ministry or the member row and returns the configured edit right.</summary>
        /// <param name="ministryId">The ministry, or null.</param>
        /// <param name="ministryMemberId">The member row, or null.</param>
        /// <returns>The configured edit right.</returns>
        public Task<MyMinistryEditRightResult?> GetEditRightAsync(int? ministryId, int? ministryMemberId)
        {
            Record(nameof(GetEditRightAsync), ministryMemberId, ministryId);
            ReceivedMinistryMemberId = ministryMemberId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(EditRight);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="ministryId">The ministry of a meeting or attachment read or of an edit right, or null.</param>
        /// <param name="meetingId">The meeting of an attachment read, or null.</param>
        public void Record(string name, object? argument, int? ministryId = null, int? meetingId = null)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            ReceivedMinistryId = ministryId;
            ReceivedMeetingId = meetingId;
        }
    }

    /// <summary>
    /// Hand-written fake of IMinistryService for the edit from Groups: every method answers with the same configured ResultArgs and records its name, the kind
    /// it received and its argument.
    /// </summary>
    public sealed class FakeMinistryService: IMinistryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the kind of the last call, or null for a call without a kind.</summary>
        public MinistryKind? ReceivedKind { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The kind, or null.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, MinistryKind? kind, object? argument)
        {
            Calls.Add(name);
            ReceivedKind = kind;
            ReceivedArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMinistriesAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistriesAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            return Record(nameof(GetMinistriesAsync), kind, query);
        }

        /// <summary>Records GetMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistryAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMinistryAsync), kind, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(MinistryKind kind)
        {
            return Record(nameof(GetOptionsAsync), kind, null);
        }

        /// <summary>Records AddMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
        {
            return Record(nameof(AddMinistryAsync), kind, input);
        }

        /// <summary>Records UpdateMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            return Record(nameof(UpdateMinistryAsync), kind, input);
        }

        /// <summary>Records DeleteMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMinistryAsync), kind, id);
        }

        /// <summary>Records GetMembersAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query)
        {
            return Record(nameof(GetMembersAsync), kind, query);
        }

        /// <summary>Records GetMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMemberAsync), kind, id);
        }

        /// <summary>Records SearchPeopleAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            return Record(nameof(SearchPeopleAsync), null, query);
        }

        /// <summary>Records AddMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input)
        {
            return Record(nameof(AddMemberAsync), kind, input);
        }

        /// <summary>Records UpdateMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input)
        {
            return Record(nameof(UpdateMemberAsync), kind, input);
        }

        /// <summary>Records DeleteMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMemberAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMemberAsync), kind, id);
        }
    }
}
