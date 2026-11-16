namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDashboardRepository: answers the configured dashboard, records the announcement ids it was asked for and can throw.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the dashboard answered.</summary>
        public DashboardResult Dashboard { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the announcement ids of the last call.</summary>
        public List<int>? LastIds { get; private set; }

        /// <summary>Records the ids and returns the configured dashboard.</summary>
        /// <param name="announcementIds">The ids asked for.</param>
        /// <returns>The configured dashboard.</returns>
        public Task<DashboardResult> GetDashboardAsync(List<int> announcementIds)
        {
            Calls++;
            LastIds = announcementIds;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Dashboard);
        }
    }

    /// <summary>
    /// Hand-written fake of IAnnouncementRepository for the dashboard tests: the list answers the configured summaries, records the query, and the other members are not used.
    /// </summary>
    public sealed class FakeAnnouncementListRepository: IAnnouncementRepository
    {
        /// <summary>Gets or sets the announcements the list answers.</summary>
        public List<AnnouncementSummaryResult> Items { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the list throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of list calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last list query.</summary>
        public AnnouncementQueryDTO? LastQuery { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AnnouncementSummaryResult>> GetAnnouncementListAsync(AnnouncementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<AnnouncementSummaryResult> { Items = Items, TotalCount = Items.Count, PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Not used by the dashboard tests.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>Null.</returns>
        public Task<AnnouncementResult?> GetAnnouncementByIdAsync(int id)
        {
            return Task.FromResult<AnnouncementResult?>(null);
        }

        /// <summary>Not used by the dashboard tests.</summary>
        /// <returns>An empty list.</returns>
        public Task<List<AnnouncementOptionResult>> GetAnnouncementOptionsAsync()
        {
            return Task.FromResult<List<AnnouncementOptionResult>>([]);
        }

        /// <summary>Not used by the dashboard tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> AddAnnouncementAsync(AnnouncementDTO input)
        {
            return Task.FromResult(0);
        }

        /// <summary>Not used by the dashboard tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Done.</returns>
        public Task<AnnouncementSaveStatus> UpdateAnnouncementAsync(AnnouncementUpdateDTO input)
        {
            return Task.FromResult(AnnouncementSaveStatus.Done);
        }

        /// <summary>Not used by the dashboard tests.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>Done.</returns>
        public Task<AnnouncementSaveStatus> DeleteAnnouncementAsync(int id)
        {
            return Task.FromResult(AnnouncementSaveStatus.Done);
        }
    }

    /// <summary>
    /// Hand-written fake of IReportRepository: every list answers an empty page with the query's paging, records its method name and query, and can throw.
    /// </summary>
    public sealed class FakeReportRepository: IReportRepository
    {
        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public object? LastQuery { get; private set; }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="query">The query.</param>
        public void Record(string name, object? query)
        {
            Calls.Add(name);
            LastQuery = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<DirectoryParishResult>> GetDirectoryParishListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetDirectoryParishListAsync), query);
            return Task.FromResult(new PagedResult<DirectoryParishResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<DirectoryMissionParishResult>> GetDirectoryMissionParishListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetDirectoryMissionParishListAsync), query);
            return Task.FromResult(new PagedResult<DirectoryMissionParishResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<DirectoryAssociationResult>> GetDirectoryAssociationListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetDirectoryAssociationListAsync), query);
            return Task.FromResult(new PagedResult<DirectoryAssociationResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<DirectoryCommunityResult>> GetDirectoryCommunityListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetDirectoryCommunityListAsync), query);
            return Task.FromResult(new PagedResult<DirectoryCommunityResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<InstituteReportResult>> GetInstituteReportListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetInstituteReportListAsync), query);
            return Task.FromResult(new PagedResult<InstituteReportResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<InstituteMemberReportResult>> GetInstituteMemberReportListAsync(InstituteMemberReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetInstituteMemberReportListAsync), query);
            return Task.FromResult(new PagedResult<InstituteMemberReportResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<InstitutionReportResult>> GetInstitutionReportListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetInstitutionReportListAsync), query);
            return Task.FromResult(new PagedResult<InstitutionReportResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<PastorTransferReportResult>> GetPastorTransferReportListAsync(PastorTransferReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetPastorTransferReportListAsync), query);
            return Task.FromResult(new PagedResult<PastorTransferReportResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns two parishes.</summary>
        /// <returns>Two parishes.</returns>
        public Task<List<ReportParishOptionResult>> GetPastorTransferReportOptionsAsync()
        {
            Record(nameof(GetPastorTransferReportOptionsAsync), null);
            return Task.FromResult<List<ReportParishOptionResult>>([new ReportParishOptionResult { Id = 1, Name = "A, Town" }, new ReportParishOptionResult { Id = 2, Name = "B, Town" }]);
        }
    }

    /// <summary>
    /// Hand-written fake of ICustomReportRepository: answers the configured values, records the run it was asked for and can throw.
    /// </summary>
    public sealed class FakeCustomReportRepository: ICustomReportRepository
    {
        /// <summary>Gets or sets the report answered by GetCustomReportByIdAsync.</summary>
        public CustomReportResult? Report { get; set; }

        /// <summary>Gets or sets the catalogue answered by GetCustomReportColumnsAsync.</summary>
        public List<CustomReportColumnResult> Catalogue { get; set; } =
        [
            new CustomReportColumnResult { Id = 401, Category = "Personal Details", Label = "Prefix" },
            new CustomReportColumnResult { Id = 402, Category = "Personal Details", Label = "First Name" },
            new CustomReportColumnResult { Id = 417, Category = "Contact Information", Label = "Mobile Number" }
        ];

        /// <summary>Gets or sets the page answered by RunCustomReportAsync.</summary>
        public CustomReportPageResult Page { get; set; } = new();

        /// <summary>Gets or sets the value answered by AddCustomReportAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateCustomReportAsync and DeleteCustomReportAsync.</summary>
        public CustomReportSaveStatus Status { get; set; } = CustomReportSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the type of the last run.</summary>
        public int RunTypeId { get; private set; }

        /// <summary>Gets the columns of the last run.</summary>
        public List<int> RunColumnIds { get; private set; } = [];

        /// <summary>Gets the type of the last catalogue read.</summary>
        public int CatalogueTypeId { get; private set; }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method name.</param>
        public void Record(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CustomReportSummaryResult>> GetCustomReportListAsync(CustomReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetCustomReportListAsync));
            return Task.FromResult(new PagedResult<CustomReportSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured report.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured report.</returns>
        public Task<CustomReportResult?> GetCustomReportByIdAsync(int id)
        {
            Record(nameof(GetCustomReportByIdAsync));
            return Task.FromResult(Report);
        }

        /// <summary>Records the type and returns the configured catalogue.</summary>
        /// <param name="typeId">The type.</param>
        /// <returns>The configured catalogue.</returns>
        public Task<List<CustomReportColumnResult>> GetCustomReportColumnsAsync(int typeId)
        {
            Record(nameof(GetCustomReportColumnsAsync));
            CatalogueTypeId = typeId;
            return Task.FromResult(Catalogue);
        }

        /// <summary>Records the run and returns the configured page.</summary>
        /// <param name="typeId">The type.</param>
        /// <param name="columnIds">The chosen columns.</param>
        /// <param name="paging">The paging.</param>
        /// <returns>The configured page.</returns>
        public Task<CustomReportPageResult> RunCustomReportAsync(int typeId, List<int> columnIds, PagedQueryDTO paging)
        {
            Record(nameof(RunCustomReportAsync));
            RunTypeId = typeId;
            RunColumnIds = columnIds;
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddCustomReportAsync(CustomReportDTO input)
        {
            Record(nameof(AddCustomReportAsync));
            return Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<CustomReportSaveStatus> UpdateCustomReportAsync(CustomReportUpdateDTO input)
        {
            Record(nameof(UpdateCustomReportAsync));
            return Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<CustomReportSaveStatus> DeleteCustomReportAsync(int id)
        {
            Record(nameof(DeleteCustomReportAsync));
            return Task.FromResult(Status);
        }
    }
}
