namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IAnnouncementRepository: answers with the configured values, counts the calls, remembers the last query and can throw.
    /// </summary>
    public sealed class FakeAnnouncementRepository: IAnnouncementRepository
    {
        /// <summary>Gets or sets the announcement answered by GetAnnouncementByIdAsync.</summary>
        public AnnouncementResult? Announcement { get; set; }

        /// <summary>Gets or sets the value answered by AddAnnouncementAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateAnnouncementAsync and DeleteAnnouncementAsync.</summary>
        public AnnouncementSaveStatus Status { get; set; } = AnnouncementSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the text of the last announcement the service handed to an add or an update.</summary>
        public string? LastContent { get; private set; }

        /// <summary>Gets the last list query.</summary>
        public AnnouncementQueryDTO? LastQuery { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<AnnouncementSummaryResult>> GetAnnouncementListAsync(AnnouncementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<AnnouncementSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured announcement.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured announcement.</returns>
        public Task<AnnouncementResult?> GetAnnouncementByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Announcement);
        }

        /// <summary>Returns two options.</summary>
        /// <returns>Two options.</returns>
        public Task<List<AnnouncementOptionResult>> GetAnnouncementOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult<List<AnnouncementOptionResult>>([new AnnouncementOptionResult { Id = -1, Name = "All" }, new AnnouncementOptionResult { Id = 7, Name = "Staff" }]);
        }

        /// <summary>Records the text and returns the configured add result.</summary>
        /// <param name="input">The announcement; its text is recorded.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddAnnouncementAsync(AnnouncementDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Calls++;
            LastContent = input.Content;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Records the text and returns the configured status.</summary>
        /// <param name="input">The announcement; its text is recorded.</param>
        /// <returns>The configured status.</returns>
        public Task<AnnouncementSaveStatus> UpdateAnnouncementAsync(AnnouncementUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Calls++;
            LastContent = input.Content;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<AnnouncementSaveStatus> DeleteAnnouncementAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }

    /// <summary>
    /// Hand-written fake of IAuthenticationService for the announcement service tests: only CheckFeatureAccessAsync is used, and it answers the configured result and records its arguments.
    /// </summary>
    public sealed class FakeFeatureAccessService: IAuthenticationService
    {
        /// <summary>Gets or sets the answer of CheckFeatureAccessAsync.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the last feature asked for.</summary>
        public DioceseFeature? LastFeature { get; private set; }

        /// <summary>Gets a value indicating whether the last check required the write right.</summary>
        public bool LastRequiresWrite { get; private set; }

        /// <summary>Gets the number of access checks.</summary>
        public int Checks { get; private set; }

        /// <summary>Not used by the announcement tests.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            return Task.FromResult(Answer);
        }

        /// <summary>Records the check and answers the configured result.</summary>
        /// <param name="feature">The feature.</param>
        /// <param name="requiresWrite">Whether write is required.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(DioceseFeature feature, bool requiresWrite)
        {
            Checks++;
            LastFeature = feature;
            LastRequiresWrite = requiresWrite;
            return Task.FromResult(Answer);
        }

        /// <summary>Not used by the announcement tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Task.FromResult(Answer);
        }

        /// <summary>Not used by the announcement tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            return Task.FromResult(Answer);
        }

        /// <summary>Not used by the announcement tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(Answer);
        }

        /// <summary>Not used by the announcement tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConsumeLoginTransferAsync(ConsumeLoginTransferDTO input)
        {
            return Task.FromResult(Answer);
        }

        /// <summary>Not used by the announcement tests.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignOutAsync()
        {
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IBishopMessageRepository: answers with the configured values, counts the calls and can throw.
    /// </summary>
    public sealed class FakeBishopMessageRepository: IBishopMessageRepository
    {
        /// <summary>Gets or sets the message answered by GetMessageAsync, or null for none.</summary>
        public BishopMessageResult? Message { get; set; }

        /// <summary>Gets or sets the value answered by SaveMessageAsync.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets the message received by the last SaveMessageAsync.</summary>
        public string? ReceivedMessage { get; private set; }

        /// <summary>Gets the change summary received by the last SaveMessageAsync.</summary>
        public string? ReceivedSummary { get; private set; }

        /// <summary>Gets or sets the value answered by RestoreMessageVersionAsync.</summary>
        public int RestoreResult { get; set; } = 1;

        /// <summary>Gets the restore body received by the last RestoreMessageVersionAsync.</summary>
        public BishopMessageRestoreDTO? ReceivedRestore { get; private set; }

        /// <summary>Gets the summary received by the last RestoreMessageVersionAsync.</summary>
        public string? ReceivedRestoreSummary { get; private set; }

        /// <summary>Gets or sets the page answered by GetMessageHistoryAsync.</summary>
        public PagedResult<BishopMessageVersionRowResult> History { get; set; } = new();

        /// <summary>Gets or sets the version answered by GetMessageVersionAsync, or null for none.</summary>
        public BishopMessageVersionResult? Version { get; set; }

        /// <summary>Gets or sets the time zone answered by GetTimeZoneAsync, or null for none configured.</summary>
        public string? TimeZoneId { get; set; }

        /// <summary>Gets the inclusive UTC lower bound received by the last GetMessageHistoryAsync.</summary>
        public DateTime? ReceivedFromUtc { get; private set; }

        /// <summary>Gets the exclusive UTC upper bound received by the last GetMessageHistoryAsync.</summary>
        public DateTime? ReceivedToUtc { get; private set; }

        /// <summary>Gets the expected version received by the last SaveMessageAsync.</summary>
        public int? ReceivedExpectedVersionNo { get; private set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Returns the configured time zone id.</summary>
        /// <returns>The configured time zone.</returns>
        public Task<string?> GetTimeZoneIdAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(TimeZoneId);
        }

        /// <summary>Returns the configured message.</summary>
        /// <returns>The configured message.</returns>
        public Task<BishopMessageResult?> GetMessageAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Message);
        }

        /// <summary>Returns the configured save result.</summary>
        /// <param name="input">The input; its text is recorded.</param>
        /// <param name="changeSummary">The summary; it is recorded.</param>
        /// <returns>The configured save result.</returns>
        public Task<int> SaveMessageAsync(BishopMessageDTO input, string? changeSummary)
        {
            ArgumentNullException.ThrowIfNull(input);
            ReceivedMessage = input.Message;
            ReceivedExpectedVersionNo = input.ExpectedVersionNo;
            ReceivedSummary = changeSummary;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(SaveResult);
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <param name="updatedFromUtc">The inclusive UTC lower bound; it is recorded.</param>
        /// <param name="updatedToUtcExclusive">The exclusive UTC upper bound; it is recorded.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<BishopMessageVersionRowResult>> GetMessageHistoryAsync(BishopMessageHistoryQueryDTO query, DateTime? updatedFromUtc, DateTime? updatedToUtcExclusive)
        {
            ReceivedFromUtc = updatedFromUtc;
            ReceivedToUtc = updatedToUtcExclusive;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(History);
        }

        /// <summary>Returns the configured version.</summary>
        /// <param name="versionNo">The version number.</param>
        /// <returns>The configured version.</returns>
        public Task<BishopMessageVersionResult?> GetMessageVersionAsync(int versionNo)
        {
            Calls++;
            if (Version is null && Message is not null && Message.VersionNo == versionNo)
            {
                return Task.FromResult<BishopMessageVersionResult?>(new BishopMessageVersionResult { VersionNo = versionNo, Message = Message.Message });
            }

            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Version);
        }

        /// <summary>Returns the configured restore result.</summary>
        /// <param name="input">The body; it is recorded.</param>
        /// <param name="changeSummary">The summary; it is recorded.</param>
        /// <returns>The configured restore result.</returns>
        public Task<int> RestoreMessageVersionAsync(BishopMessageRestoreDTO input, string? changeSummary)
        {
            ReceivedRestore = input;
            ReceivedRestoreSummary = changeSummary;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(RestoreResult);
        }
    }
}
