namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IReportRepository: answers with the configured letterhead and counts its calls.
    /// </summary>
    public sealed class FakeReportRepository: IReportRepository
    {
        /// <summary>Gets or sets the letterhead, or null when the parish is gone.</summary>
        public ReportHeaderResult? Header { get; set; } = new()
        {
            ParishName = "Saint Mary",
            AddressLine1 = "1 Main Street",
            City = "Springfield",
            ZipCode = "12345",
            DioceseName = "Diocese Of Springfield",
            PrintedBy = "Jane Doe"
        };

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured letterhead.</summary>
        /// <returns>The letterhead.</returns>
        public Task<ReportHeaderResult?> GetHeaderAsync()
        {
            Calls++;
            return Task.FromResult(Header);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberReportRepository: answers every report with the configured pages, records the method and the query it received (a copy of
    /// the paging at the time of the call) and can throw.
    /// </summary>
    public sealed class FakeMemberReportRepository: IMemberReportRepository
    {
        /// <summary>Gets or sets the birthday page.</summary>
        public PagedResult<MemberReportRowResult> Birthdays { get; set; } = new()
        {
            Items = [new MemberReportRowResult { Id = 1, Code = "M1", FullName = "Doe, John", FamilyName = "Doe", DateOfBirth = new DateTime(1990, 3, 4), Mobile = "555", Email = "j@x.org" }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the page of the registered and parish member reports.</summary>
        public PagedResult<MemberListReportResult> Members { get; set; } = new()
        {
            Items = [new MemberListReportResult { Id = 2, Code = "M2", FullName = "Roe, Ann", FamilyName = "Roe", DateOfBirth = new DateTime(1985, 5, 6), Mobile = "556", RegisteredOn = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc), City = "Springfield", IsActive = true, Gender = 1, MaritalStatus = 2 }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the member notes page.</summary>
        public PagedResult<MemberNoteReportResult> Notes { get; set; } = new()
        {
            Items = [new MemberNoteReportResult { Id = 3, Code = "M3", FullName = "Poe, Al", FamilyName = "Poe", Mobile = "557", NoteId = 9, NoteDate = new DateTime(2026, 11, 2), Title = "Visit", Notes = "Visited the family." }],
            TotalCount = 1
        };

        /// <summary>Gets or sets a value indicating whether a call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public PagedQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Gets the page size of the last query at the time of the call.</summary>
        public int ReceivedPageSize { get; private set; }

        /// <summary>Gets the page number of the last query at the time of the call.</summary>
        public int ReceivedPageNumber { get; private set; }

        /// <summary>Records the call and answers the birthday page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MemberReportRowResult>> GetBirthdaysAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetBirthdaysAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Birthdays);
        }

        /// <summary>Records the call and answers the member page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MemberListReportResult>> GetRegisteredMembersAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetRegisteredMembersAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the call and answers the member page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MemberListReportResult>> GetParishMembersAsync(ParishMemberReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetParishMembersAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the call and answers the notes page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MemberNoteReportResult>> GetMemberNotesAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetMemberNotesAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Notes);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="query">The query.</param>
        private void Record(string name, PagedQueryDTO query)
        {
            Calls.Add(name);
            ReceivedQuery = query;
            ReceivedPageSize = query.PageSize;
            ReceivedPageNumber = query.PageNumber;
        }
    }

    /// <summary>
    /// Hand-written fake of IDirectoryReportRepository: answers with the configured page and family, records the calls and can throw.
    /// </summary>
    public sealed class FakeDirectoryReportRepository: IDirectoryReportRepository
    {
        /// <summary>Gets or sets the directory page.</summary>
        public PagedResult<DirectoryEntryResult> Page { get; set; } = new()
        {
            Items =
            [
                new DirectoryEntryResult { Id = 1, Code = "F1", Name = "Doe", HeadName = "Doe, John", MemberCount = 3, Mobile = "555", Email = "doe@x.org", RegisteredOn = new DateTime(2020, 1, 2), IsActive = true, Gender = 0, MaritalStatus = 1, FamilyName = "Doe", Position = "Pastor", DateOfBirth = new DateTime(1970, 1, 1) }
            ],
            TotalCount = 1
        };

        /// <summary>Gets or sets the family, or null when it is not of the parish.</summary>
        public DirectoryFamilyResult? Family { get; set; } = new() { Id = 4, Code = "F4", Name = "Doe", Members = [new DirectoryFamilyMemberResult { Id = 7, Name = "Doe, John", IsHead = true }] };

        /// <summary>Gets or sets a value indicating whether a call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the page size of the last query at the time of the call.</summary>
        public int ReceivedPageSize { get; private set; }

        /// <summary>Gets the last family identifier received.</summary>
        public int ReceivedFamilyId { get; private set; }

        /// <summary>Records the call and answers the page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DirectoryEntryResult>> GetDirectoryAsync(DirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls.Add(nameof(GetDirectoryAsync));
            ReceivedPageSize = query.PageSize;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and answers the family.</summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The family.</returns>
        public Task<DirectoryFamilyResult?> GetFamilyAsync(int familyId)
        {
            Calls.Add(nameof(GetFamilyAsync));
            ReceivedFamilyId = familyId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Family);
        }
    }

    /// <summary>
    /// Hand-written fake of IParishReportRepository: answers with the configured options, statistics and pages, records the calls and can throw.
    /// </summary>
    public sealed class FakeParishReportRepository: IParishReportRepository
    {
        /// <summary>Gets or sets the family statistics filter lists.</summary>
        public FamilyStatisticsOptionsResult Options { get; set; } = new() { Years = [2026, 2025], Churches = [new LookupResult { Id = 12, Name = "Saint Mary" }] };

        /// <summary>Gets or sets the statistics, or null when the church is not of the parish.</summary>
        public FamilyStatisticsResult? Statistics { get; set; } = new()
        {
            Year = 2025,
            ChurchName = "Saint Mary",
            Months = [new FamilyStatisticsMonthResult { MonthNumber = 1, NewFamilies = 4, ActiveFamilies = 40, InactiveFamilies = 1, DeletedFamilies = 2, TransferredFamilies = 3 }, new FamilyStatisticsMonthResult { MonthNumber = 2, ActiveFamilies = 41 }]
        };

        /// <summary>Gets or sets the ministries of a kind.</summary>
        public List<LookupResult> Ministries { get; set; } = [new LookupResult { Id = 9, Name = "Youth Group" }];

        /// <summary>Gets or sets the ministry members page.</summary>
        public PagedResult<MinistryMemberReportResult> Members { get; set; } = new()
        {
            Items = [new MinistryMemberReportResult { Id = 1, MinistryId = 9, MinistryName = "Youth Group", PersonName = "Doe, Ann", PersonTypeName = "Member", ManagementRoleName = "Director", DateFrom = new DateTime(2021, 1, 1), DateTo = new DateTime(2022, 2, 1), Status = 3 }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the parish ministries page.</summary>
        public PagedResult<MinistryReportResult> MinistryPage { get; set; } = new()
        {
            Items = [new MinistryReportResult { Id = 9, Kind = MinistryKind.Council, Name = "Finance Council", DirectorNames = "Doe, Ann", EstablishedOn = new DateTime(2019, 5, 1), IsActive = false, ActiveMemberCount = 6 }],
            TotalCount = 1
        };

        /// <summary>Gets or sets a value indicating whether a call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the page size of the last paged query at the time of the call.</summary>
        public int ReceivedPageSize { get; private set; }

        /// <summary>Gets the page number of the last paged query at the time of the call.</summary>
        public int ReceivedPageNumber { get; private set; }

        /// <summary>Gets the last statistics query received.</summary>
        public FamilyStatisticsQueryDTO? ReceivedStatisticsQuery { get; private set; }

        /// <summary>Gets the last ministry kind received by GetMinistryOptionsAsync.</summary>
        public MinistryKind? ReceivedKind { get; private set; }

        /// <summary>Records the call and answers the filter lists.</summary>
        /// <returns>The lists.</returns>
        public Task<FamilyStatisticsOptionsResult> GetFamilyStatisticsOptionsAsync()
        {
            Calls.Add(nameof(GetFamilyStatisticsOptionsAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the call and answers the statistics.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The statistics.</returns>
        public Task<FamilyStatisticsResult?> GetFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls.Add(nameof(GetFamilyStatisticsAsync));
            ReceivedStatisticsQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Statistics);
        }

        /// <summary>Records the call and answers the ministries.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The ministries.</returns>
        public Task<List<LookupResult>> GetMinistryOptionsAsync(MinistryKind kind)
        {
            Calls.Add(nameof(GetMinistryOptionsAsync));
            ReceivedKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Ministries);
        }

        /// <summary>Records the call and answers the members page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MinistryMemberReportResult>> GetMinistryMembersAsync(MinistryMemberReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetMinistryMembersAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the call and answers the ministries page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MinistryReportResult>> GetMinistriesAsync(MinistryReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetMinistriesAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(MinistryPage);
        }

        /// <summary>Records a paged call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="query">The query.</param>
        private void Record(string name, PagedQueryDTO query)
        {
            Calls.Add(name);
            ReceivedPageSize = query.PageSize;
            ReceivedPageNumber = query.PageNumber;
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentReportRepository: answers every report with the configured page, records the method and the query it received (a copy of the
    /// paging at the time of the call) and can throw.
    /// </summary>
    public sealed class FakeSacramentReportRepository: ISacramentReportRepository
    {
        /// <summary>Gets or sets the baptism page.</summary>
        public PagedResult<BaptismReportResult> Baptisms { get; set; } = new()
        {
            Items = [new BaptismReportResult { Id = 1, Code = "B1", PersonName = "Doe, John Paul", FamilyName = "Doe", BaptismName = "Johannes", FatherName = "Jim Doe", MotherName = "Jane Doe", GodfatherName = "Gus Godfather", DateOfBirth = new DateTime(2000, 1, 2), BaptismDate = new DateTime(2026, 11, 5), Place = "Saint Mary Church", MinisterName = "Fr Smith", BookNumber = "4", BookPage = "12", EntryNumber = "7" }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the eucharist page.</summary>
        public PagedResult<EucharistReportResult> Eucharists { get; set; } = new()
        {
            Items = [new EucharistReportResult { Id = 2, Code = "E1", PersonName = "Roe, Ann", FamilyName = "Roe", FatherName = "Rob Roe", EucharistDate = new DateTime(2026, 11, 6), ReconciliationDate = new DateTime(2026, 10, 30), Place = "Saint Mary Church", MinisterName = "Fr Jones" }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the confirmation page.</summary>
        public PagedResult<ConfirmationReportResult> Confirmations { get; set; } = new()
        {
            Items = [new ConfirmationReportResult { Id = 3, Code = "C1", PersonName = "Gamma, Cal", ConfirmationName = "Paulus", SponsorName = "Sam Sponsor", ConfirmationDate = new DateTime(2026, 11, 7), Place = "Cathedral", MinisterName = "Bishop Brown" }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the matrimony page.</summary>
        public PagedResult<MatrimonyReportResult> Matrimonies { get; set; } = new()
        {
            Items = [new MatrimonyReportResult { Id = 4, Code = "X1", GroomName = "Groom, Gus", GroomFatherName = "Gf", BrideName = "Bride, Bea Lee", BrideMotherName = "Bm", MarriageDate = new DateTime(2026, 11, 8), FirstWitnessName = "Wit One", SecondWitnessName = "Wit Two", Place = "Saint Mary Church", MinisterName = "Fr Smith", BookNumber = "9" }],
            TotalCount = 1
        };

        /// <summary>Gets or sets the funeral page.</summary>
        public PagedResult<FuneralReportResult> Funerals { get; set; } = new()
        {
            Items = [new FuneralReportResult { Id = 5, Code = "D1", PersonName = "Delta, Dan", FamilyName = "Delta", DateOfDeath = new DateTime(2026, 11, 9), PlaceOfDeath = "Home", CauseOfDeath = "Age", SpouseName = "Dora Delta", BurialDate = new DateTime(2026, 11, 12), BurialPlace = "Town Cemetery", Place = "Saint Mary Church", MinisterName = "Fr Smith" }],
            TotalCount = 1
        };

        /// <summary>Gets or sets a value indicating whether a call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public ReportRangeQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Gets the page size of the last query at the time of the call.</summary>
        public int ReceivedPageSize { get; private set; }

        /// <summary>Gets the page number of the last query at the time of the call.</summary>
        public int ReceivedPageNumber { get; private set; }

        /// <summary>Sets the total count of every page.</summary>
        /// <param name="total">The total count.</param>
        public void SetTotal(int total)
        {
            Baptisms.TotalCount = total;
            Eucharists.TotalCount = total;
            Confirmations.TotalCount = total;
            Matrimonies.TotalCount = total;
            Funerals.TotalCount = total;
        }

        /// <summary>Records the call and answers the baptism page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<BaptismReportResult>> GetBaptismReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetBaptismReportAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Baptisms);
        }

        /// <summary>Records the call and answers the eucharist page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<EucharistReportResult>> GetEucharistReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetEucharistReportAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Eucharists);
        }

        /// <summary>Records the call and answers the confirmation page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<ConfirmationReportResult>> GetConfirmationReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetConfirmationReportAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Confirmations);
        }

        /// <summary>Records the call and answers the matrimony page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MatrimonyReportResult>> GetMatrimonyReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetMatrimonyReportAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Matrimonies);
        }

        /// <summary>Records the call and answers the funeral page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<FuneralReportResult>> GetFuneralReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetFuneralReportAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Funerals);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="query">The query.</param>
        private void Record(string name, ReportRangeQueryDTO query)
        {
            Calls.Add(name);
            ReceivedQuery = query;
            ReceivedPageSize = query.PageSize;
            ReceivedPageNumber = query.PageNumber;
        }
    }

    /// <summary>
    /// Hand-written fake of IMailingLabelRepository: answers the configured labels (or as many generated ones as asked), records the query and the cap, and can
    /// throw.
    /// </summary>
    public sealed class FakeMailingLabelRepository: IMailingLabelRepository
    {
        /// <summary>Gets or sets the labels.</summary>
        public List<MailingLabelResult> Labels { get; set; } =
        [
            new MailingLabelResult { Id = 1, AddressTo = "To the Alpha Family", AddressLine1 = "1 Main St", CityLine = "Town, Alabama 12345" },
            new MailingLabelResult { Id = 2, AddressTo = "To the Beta Family", AddressLine1 = "9 Abroad Rd", CityLine = "Faraway, 999", CountryName = "Canada" }
        ];

        /// <summary>Gets or sets a value indicating whether a call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query received.</summary>
        public MailingLabelQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Gets the last cap received.</summary>
        public int ReceivedMaxRows { get; private set; }

        /// <summary>Records the call and answers the labels.</summary>
        /// <param name="query">The query.</param>
        /// <param name="maxRows">The cap.</param>
        /// <returns>The labels.</returns>
        public Task<List<MailingLabelResult>> GetMailingLabelsAsync(MailingLabelQueryDTO query, int maxRows)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            ReceivedQuery = query;
            ReceivedMaxRows = maxRows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Labels);
        }
    }

    /// <summary>
    /// Hand-written fake of ICustomReportRepository: answers the configured catalogue, list, report, run page and save outcome, records the calls and the run
    /// arguments, and can throw.
    /// </summary>
    public sealed class FakeCustomReportRepository: ICustomReportRepository
    {
        /// <summary>Gets or sets the catalogue.</summary>
        public List<CustomReportColumnResult> Columns { get; set; } = [new CustomReportColumnResult { Id = 12, Category = "Member Details", Label = "Last Name", ColumnName = "LastName" }];

        /// <summary>Gets or sets the list page.</summary>
        public PagedResult<CustomReportListResult> List { get; set; } = new() { Items = [new CustomReportListResult { Id = 5, Code = "CR/MR/0001", Name = "Member Sacraments" }], TotalCount = 1 };

        /// <summary>Gets or sets the report, or null when not found.</summary>
        public CustomReportResult? Report { get; set; } = new()
        {
            Id = 5,
            Code = "CR/MR/0001",
            ReportType = CustomReportType.Member,
            Name = "Member Sacraments",
            Description = "Baptisms of the members",
            Columns =
            [
                new CustomReportColumnResult { Id = 12, Category = "Member Details", Label = "Last Name", ColumnName = "LastName" },
                new CustomReportColumnResult { Id = 40, Category = "Sacraments", Label = "Baptism Date", ColumnName = "BaptismDate", ValueKind = 1 }
            ]
        };

        /// <summary>Gets or sets the page a run answers.</summary>
        public CustomReportDataResult Data { get; set; } = new()
        {
            Columns =
            [
                new CustomReportColumnResult { Id = 12, Category = "Member Details", Label = "Last Name", ColumnName = "LastName" },
                new CustomReportColumnResult { Id = 40, Category = "Sacraments", Label = "Baptism Date", ColumnName = "BaptismDate", ValueKind = 1 }
            ],
            Rows = [new CustomReportRowResult { Id = 1, Values = ["Alpha", new DateTime(1990, 7, 1)] }, new CustomReportRowResult { Id = 2, Values = ["Beta", null] }],
            TotalCount = 2
        };

        /// <summary>Gets or sets the outcome of a save, update or delete.</summary>
        public int Outcome { get; set; } = 9;

        /// <summary>Gets or sets a value indicating whether a call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last type received.</summary>
        public CustomReportType? ReceivedType { get; private set; }

        /// <summary>Gets the last columns a run received.</summary>
        public List<int> ReceivedColumns { get; private set; } = [];

        /// <summary>Gets the last page number a run received.</summary>
        public int ReceivedPageNumber { get; private set; }

        /// <summary>Gets the last page size a run received.</summary>
        public int ReceivedPageSize { get; private set; }

        /// <summary>Records the call and answers the catalogue.</summary>
        /// <param name="reportType">The type.</param>
        /// <returns>The catalogue.</returns>
        public Task<List<CustomReportColumnResult>> GetColumnsAsync(CustomReportType reportType)
        {
            Record(nameof(GetColumnsAsync));
            ReceivedType = reportType;
            return Task.FromResult(Columns);
        }

        /// <summary>Records the call and answers the list.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<CustomReportListResult>> GetReportsAsync(CustomReportListQueryDTO query)
        {
            Record(nameof(GetReportsAsync));
            return Task.FromResult(List);
        }

        /// <summary>Records the call and answers the report.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The report or null.</returns>
        public Task<CustomReportResult?> GetReportAsync(int id)
        {
            Record(nameof(GetReportAsync));
            return Task.FromResult(Report);
        }

        /// <summary>Records the call and answers the outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<CustomReportSaveResult> AddReportAsync(CustomReportDTO input)
        {
            Record(nameof(AddReportAsync));
            return Task.FromResult(new CustomReportSaveResult { Result = Outcome });
        }

        /// <summary>Records the call and answers the outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<CustomReportSaveResult> UpdateReportAsync(CustomReportUpdateDTO input)
        {
            Record(nameof(UpdateReportAsync));
            return Task.FromResult(new CustomReportSaveResult { Result = Outcome });
        }

        /// <summary>Records the call and answers the outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<CustomReportSaveResult> DeleteReportAsync(int id)
        {
            Record(nameof(DeleteReportAsync));
            return Task.FromResult(new CustomReportSaveResult { Result = Outcome });
        }

        /// <summary>Records the call and its arguments and answers the page.</summary>
        /// <param name="reportType">The type.</param>
        /// <param name="columnIds">The columns.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="pageSize">The page size.</param>
        /// <returns>The page.</returns>
        public Task<CustomReportDataResult> RunAsync(CustomReportType reportType, IReadOnlyList<int> columnIds, int pageNumber, int pageSize)
        {
            Record(nameof(RunAsync));
            ReceivedType = reportType;
            ReceivedColumns = [.. columnIds];
            ReceivedPageNumber = pageNumber;
            ReceivedPageSize = pageSize;
            return Task.FromResult(Data);
        }

        /// <summary>Records a call and throws when asked.</summary>
        /// <param name="name">The method name.</param>
        private void Record(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }
    }
}
