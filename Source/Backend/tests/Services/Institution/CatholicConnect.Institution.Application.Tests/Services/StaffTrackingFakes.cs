namespace CatholicConnect.Institution.Application.Tests.Services
{
    /// <summary>
    /// A hand-written fake of ISafeEnvironmentRepository (IN5): configurable answers, the records received, and a switch that makes every call throw.
    /// </summary>
    public sealed class FakeSafeEnvironmentRepository: ISafeEnvironmentRepository
    {
        /// <summary>Gets or sets the record answered by GetAsync.</summary>
        public SafeEnvironmentResult? Record { get; set; } = new() { Id = 4, BackgroundCheckResult = 1, Status = 1, IsCurrent = true };

        /// <summary>Gets or sets the copy answered by GetFileAsync.</summary>
        public StaffTrackingFileResult? File { get; set; } = new() { FileName = "stored.pdf", OriginalFileName = "clearance.pdf", ContentType = "application/pdf" };

        /// <summary>Gets or sets the Result of AddAsync.</summary>
        public int Outcome { get; set; } = 4;

        /// <summary>Gets or sets the answer of UpdateAsync and DeleteAsync.</summary>
        public StaffTrackingWriteResult Written { get; set; } = new() { Result = 1, FileName = "old.pdf" };

        /// <summary>Gets the records received by AddAsync and UpdateAsync.</summary>
        public List<SafeEnvironmentRecordDTO> Records { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Throws when configured.</summary>
        public void Touch()
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Answers the configured record.</summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The record.</returns>
        public Task<SafeEnvironmentResult?> GetAsync(int staffId)
        {
            Touch();
            return Task.FromResult(Record);
        }

        /// <summary>Answers the configured copy.</summary>
        /// <param name="id">The record.</param>
        /// <returns>The copy.</returns>
        public Task<StaffTrackingFileResult?> GetFileAsync(int id)
        {
            Touch();
            return Task.FromResult(File);
        }

        /// <summary>Records the insert.</summary>
        /// <param name="record">The record.</param>
        /// <returns>The configured Result.</returns>
        public Task<int> AddAsync(SafeEnvironmentRecordDTO record)
        {
            Touch();
            Records.Add(record);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the update.</summary>
        /// <param name="record">The record.</param>
        /// <returns>The configured answer.</returns>
        public Task<StaffTrackingWriteResult> UpdateAsync(SafeEnvironmentRecordDTO record)
        {
            Touch();
            Records.Add(record);
            return Task.FromResult(Written);
        }

        /// <summary>Answers the delete.</summary>
        /// <param name="id">The record.</param>
        /// <returns>The configured answer.</returns>
        public Task<StaffTrackingWriteResult> DeleteAsync(int id)
        {
            Touch();
            return Task.FromResult(Written);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffCredentialRepository (IN5).
    /// </summary>
    public sealed class FakeStaffCredentialRepository: IStaffCredentialRepository
    {
        /// <summary>Gets or sets the credential answered by GetByIdAsync.</summary>
        public StaffCredentialDetailResult? Credential { get; set; } = new() { Id = 7, CredentialTypeName = "Catechist Basic", ExpiryStatus = 1 };

        /// <summary>Gets or sets the copy answered by GetFileAsync.</summary>
        public StaffTrackingFileResult? File { get; set; } = new() { FileName = "stored.png", OriginalFileName = "licence.png", ContentType = "image/png" };

        /// <summary>Gets or sets the Result of AddAsync.</summary>
        public int Outcome { get; set; } = 7;

        /// <summary>Gets or sets the answer of UpdateAsync and DeleteAsync.</summary>
        public StaffTrackingWriteResult Written { get; set; } = new() { Result = 1 };

        /// <summary>Gets the records received.</summary>
        public List<StaffCredentialRecordDTO> Records { get; } = [];

        /// <summary>Gets the kinds asked for by GetTypesAsync.</summary>
        public List<byte?> Kinds { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Throws when configured.</summary>
        public void Touch()
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<StaffCredentialResult>> GetListAsync(StaffCredentialQueryDTO query)
        {
            Touch();
            return Task.FromResult(new PagedResult<StaffCredentialResult> { Items = [], TotalCount = 0 });
        }

        /// <summary>Answers the configured credential.</summary>
        /// <param name="id">The credential.</param>
        /// <returns>The credential.</returns>
        public Task<StaffCredentialDetailResult?> GetByIdAsync(int id)
        {
            Touch();
            return Task.FromResult(Credential);
        }

        /// <summary>Records the kind and answers one type.</summary>
        /// <param name="credentialKind">The kind.</param>
        /// <returns>The types.</returns>
        public Task<List<CredentialTypeResult>> GetTypesAsync(byte? credentialKind)
        {
            Touch();
            Kinds.Add(credentialKind);
            return Task.FromResult<List<CredentialTypeResult>>([new CredentialTypeResult { Id = 9, Name = "Other" }]);
        }

        /// <summary>Answers the configured copy.</summary>
        /// <param name="id">The credential.</param>
        /// <returns>The copy.</returns>
        public Task<StaffTrackingFileResult?> GetFileAsync(int id)
        {
            Touch();
            return Task.FromResult(File);
        }

        /// <summary>Records the insert.</summary>
        /// <param name="record">The record.</param>
        /// <returns>The configured Result.</returns>
        public Task<int> AddAsync(StaffCredentialRecordDTO record)
        {
            Touch();
            Records.Add(record);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the update.</summary>
        /// <param name="record">The record.</param>
        /// <returns>The configured answer.</returns>
        public Task<StaffTrackingWriteResult> UpdateAsync(StaffCredentialRecordDTO record)
        {
            Touch();
            Records.Add(record);
            return Task.FromResult(Written);
        }

        /// <summary>Answers the delete.</summary>
        /// <param name="id">The credential.</param>
        /// <returns>The configured answer.</returns>
        public Task<StaffTrackingWriteResult> DeleteAsync(int id)
        {
            Touch();
            return Task.FromResult(Written);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffRecognitionRepository (IN5).
    /// </summary>
    public sealed class FakeStaffRecognitionRepository: IStaffRecognitionRepository
    {
        /// <summary>Gets or sets the service record.</summary>
        public StaffServiceRecordResult? ServiceRecord { get; set; } = new() { ServiceDays = 3700, YearsOfService = 10.1m, IsCurrent = true };

        /// <summary>Gets or sets the award answered by GetByIdAsync.</summary>
        public StaffRecognitionDetailResult? Award { get; set; } = new() { Id = 3, Title = "10 Years Of Service" };

        /// <summary>Gets or sets the Result of the writes.</summary>
        public int Outcome { get; set; } = 3;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Throws when configured.</summary>
        public void Touch()
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Answers the service record.</summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The service record.</returns>
        public Task<StaffServiceRecordResult?> GetServiceRecordAsync(int staffId)
        {
            Touch();
            return Task.FromResult(ServiceRecord);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<StaffRecognitionResult>> GetListAsync(StaffRecognitionQueryDTO query)
        {
            Touch();
            return Task.FromResult(new PagedResult<StaffRecognitionResult> { Items = [], TotalCount = 0 });
        }

        /// <summary>Answers the configured award.</summary>
        /// <param name="id">The award.</param>
        /// <returns>The award.</returns>
        public Task<StaffRecognitionDetailResult?> GetByIdAsync(int id)
        {
            Touch();
            return Task.FromResult(Award);
        }

        /// <summary>Answers the configured Result.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The Result.</returns>
        public Task<int> AddAsync(StaffRecognitionDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the configured Result.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The Result.</returns>
        public Task<int> UpdateAsync(StaffRecognitionUpdateDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the configured Result.</summary>
        /// <param name="id">The award.</param>
        /// <returns>The Result.</returns>
        public Task<int> DeleteAsync(int id)
        {
            Touch();
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffExitRepository (IN5).
    /// </summary>
    public sealed class FakeStaffExitRepository: IStaffExitRepository
    {
        /// <summary>Gets or sets the exit answered by GetAsync.</summary>
        public StaffExitResult? Exit { get; set; } = new() { IsCurrent = true };

        /// <summary>Gets or sets the Result of the writes.</summary>
        public int Outcome { get; set; } = 5;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Throws when configured.</summary>
        public void Touch()
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Answers the configured exit.</summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The exit.</returns>
        public Task<StaffExitResult?> GetAsync(int staffId)
        {
            Touch();
            return Task.FromResult(Exit);
        }

        /// <summary>Answers two reasons.</summary>
        /// <returns>The reasons.</returns>
        public Task<List<StaffTrackingOptionResult>> GetReasonsAsync()
        {
            Touch();
            return Task.FromResult<List<StaffTrackingOptionResult>>([new() { Id = 1, Name = "Resigned" }, new() { Id = 2, Name = "Retired" }]);
        }

        /// <summary>Answers the configured Result.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The Result.</returns>
        public Task<int> AddAsync(StaffExitDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the configured Result.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The Result.</returns>
        public Task<int> UpdateAsync(StaffExitUpdateDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A hand-written fake of IComplianceRenewalRepository (IN5).
    /// </summary>
    public sealed class FakeComplianceRenewalRepository: IComplianceRenewalRepository
    {
        /// <summary>Gets or sets the counts.</summary>
        public ComplianceSummaryResult Summary { get; set; } = new() { Overdue = 2, DueIn30 = 3, DueIn60 = 4, DueIn90 = 6, CurrentStaff = 40 };

        /// <summary>Gets the queries received.</summary>
        public List<ComplianceRenewalQueryDTO> Queries { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Records the query and answers one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<ComplianceRenewalResult>> GetListAsync(ComplianceRenewalQueryDTO query)
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            Queries.Add(query);
            return Task.FromResult(new PagedResult<ComplianceRenewalResult> { Items = [new ComplianceRenewalResult { ItemKind = 1, ItemId = 4, ItemName = "Safe Environment", DaysLeft = -3, Status = 3 }], TotalCount = 1 });
        }

        /// <summary>Answers the counts.</summary>
        /// <returns>The counts.</returns>
        public Task<ComplianceSummaryResult> GetSummaryAsync()
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            return Task.FromResult(Summary);
        }
    }

    /// <summary>
    /// A hand-written fake of IComplianceReminderRepository (IN5): the due items and recipients to answer and the reminders recorded as sent.
    /// </summary>
    public sealed class FakeComplianceReminderRepository: IComplianceReminderRepository
    {
        /// <summary>Gets the due items.</summary>
        public List<ComplianceReminderItemResult> Items { get; } = [];

        /// <summary>Gets the recipients.</summary>
        public List<ComplianceReminderRecipientResult> Recipients { get; } = [];

        /// <summary>Gets the institutions whose recipients were asked for.</summary>
        public List<int> AskedInstitutions { get; } = [];

        /// <summary>Gets the reminders recorded as sent.</summary>
        public List<ComplianceReminderSentDTO> Recorded { get; } = [];

        /// <summary>Gets or sets a value indicating whether reading the items throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Answers the due items.</summary>
        /// <returns>The items.</returns>
        public Task<List<ComplianceReminderItemResult>> GetDueItemsAsync()
        {
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            return Task.FromResult(Items);
        }

        /// <summary>Records the institutions and answers the recipients.</summary>
        /// <param name="institutionIds">The institutions.</param>
        /// <returns>The recipients.</returns>
        public Task<List<ComplianceReminderRecipientResult>> GetRecipientsAsync(IReadOnlyCollection<int> institutionIds)
        {
            AskedInstitutions.AddRange(institutionIds);
            return Task.FromResult(Recipients);
        }

        /// <summary>Records the sent reminders.</summary>
        /// <param name="sent">The reminders.</param>
        /// <returns>The number recorded.</returns>
        public Task<int> RecordSentAsync(IReadOnlyCollection<ComplianceReminderSentDTO> sent)
        {
            ArgumentNullException.ThrowIfNull(sent);
            Recorded.AddRange(sent);
            return Task.FromResult(sent.Count);
        }
    }
}
