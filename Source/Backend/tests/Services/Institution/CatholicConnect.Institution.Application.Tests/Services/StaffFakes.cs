namespace CatholicConnect.Institution.Application.Tests.Services
{
    /// <summary>
    /// A hand-written fake of IStaffRepository: every write answers Outcome, the reads answer the configured rows; it records the calls and can throw.
    /// </summary>
    public sealed class FakeStaffRepository: IStaffRepository
    {
        /// <summary>Gets or sets the answer of every write.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the holder's name AddStaffAsync and UpdateStaffAsync answer with Outcome (a Head role held by another person).</summary>
        public string? HolderName { get; set; }

        /// <summary>Gets or sets the answer of PrepareSignInAsync.</summary>
        public int PrepareOutcome { get; set; } = 7;

        /// <summary>Gets or sets the row GetStaffAsync answers.</summary>
        public StaffDetailResult? Detail { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call and throws when asked.</summary>
        /// <param name="name">The method name.</param>
        public void Record(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException("Test failure.");
            }
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<StaffListResult>> GetStaffListAsync(StaffQueryDTO query)
        {
            Record(nameof(GetStaffListAsync));
            return Task.FromResult(new PagedResult<StaffListResult>());
        }

        /// <summary>Answers Detail.</summary>
        /// <param name="id">The row.</param>
        /// <returns>Detail.</returns>
        public Task<StaffDetailResult?> GetStaffAsync(int id)
        {
            Record(nameof(GetStaffAsync));
            return Task.FromResult(Detail);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<StaffPersonResult>> SearchPeopleAsync(StaffPersonQueryDTO query)
        {
            Record(nameof(SearchPeopleAsync));
            return Task.FromResult(new PagedResult<StaffPersonResult>());
        }

        /// <summary>Answers Outcome with HolderName.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Outcome with HolderName.</returns>
        public Task<StaffSaveResult> AddStaffAsync(StaffDTO input)
        {
            Record(nameof(AddStaffAsync));
            return Task.FromResult(new StaffSaveResult { Result = Outcome, HolderName = HolderName });
        }

        /// <summary>Answers Outcome with HolderName.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Outcome with HolderName.</returns>
        public Task<StaffSaveResult> UpdateStaffAsync(StaffUpdateDTO input)
        {
            Record(nameof(UpdateStaffAsync));
            return Task.FromResult(new StaffSaveResult { Result = Outcome, HolderName = HolderName });
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Outcome.</returns>
        public Task<int> EndStaffAsync(StaffEndDTO input)
        {
            Record(nameof(EndStaffAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers PrepareOutcome.</summary>
        /// <param name="id">The row.</param>
        /// <returns>PrepareOutcome.</returns>
        public Task<int> PrepareSignInAsync(int id)
        {
            Record(nameof(PrepareSignInAsync));
            return Task.FromResult(PrepareOutcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The row.</param>
        /// <returns>Outcome.</returns>
        public Task<int> RevokeSignInAsync(int id)
        {
            Record(nameof(RevokeSignInAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Outcome.</returns>
        public Task<int> SetAdminAsync(StaffAdminDTO input)
        {
            Record(nameof(SetAdminAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The row.</param>
        /// <returns>Outcome.</returns>
        public Task<int> DeleteStaffAsync(int id)
        {
            Record(nameof(DeleteStaffAsync));
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A hand-written fake of IInstitutionInvitationService for the staff features: records the staff rows it was asked to invite and answers Outcome.
    /// </summary>
    public sealed class FakeStaffInvitationService: IInstitutionInvitationService
    {
        /// <summary>Gets or sets the outcome of every invitation.</summary>
        public InstitutionInvitationOutcome Outcome { get; set; } = InstitutionInvitationOutcome.Invited;

        /// <summary>Gets the staff rows invited, in order.</summary>
        public List<int?> Invited { get; } = [];

        /// <summary>Records the Admin invitation (not used by the staff features).</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>Outcome.</returns>
        public Task<InstitutionInvitationOutcome> InviteAdminAsync(int institutionId)
        {
            Invited.Add(null);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the staff row and answers Outcome.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <param name="staffId">The staff row.</param>
        /// <returns>Outcome.</returns>
        public Task<InstitutionInvitationOutcome> InviteStaffAsync(int institutionId, int? staffId)
        {
            Invited.Add(staffId);
            return Task.FromResult(Outcome);
        }

        /// <summary>Not used by the staff features.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Success.</returns>
        public Task<ResultArgs> RevokeAdminAsync(InstitutionAdministratorRevokeDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used by the staff features.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Success.</returns>
        public Task<ResultArgs> ReplaceAdminAsync(InstitutionAdministratorReplaceDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffAccessRepository.
    /// </summary>
    public sealed class FakeStaffAccessRepository: IStaffAccessRepository
    {
        /// <summary>Gets or sets the answer of GetStaffAccessAsync.</summary>
        public StaffAccessResult Access { get; set; } = new() { Result = 1, PortalRole = 2 };

        /// <summary>Gets or sets the answer of SaveStaffAccessAsync.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Answers Access.</summary>
        /// <param name="staffId">The row.</param>
        /// <returns>Access.</returns>
        public Task<StaffAccessResult> GetStaffAccessAsync(int staffId)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Access);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>Outcome.</returns>
        public Task<int> SaveStaffAccessAsync(StaffAccessDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffImportRepository.
    /// </summary>
    public sealed class FakeStaffImportRepository: IStaffImportRepository
    {
        /// <summary>Gets or sets the findings of CheckRowsAsync.</summary>
        public List<StaffImportFindingResult> Findings { get; set; } = [];

        /// <summary>Gets or sets the answer of CommitRowsAsync.</summary>
        public StaffImportOutcomeResult Commit { get; set; } = new();

        /// <summary>Gets the rows the last call received.</summary>
        public IReadOnlyList<StaffImportRowDTO> LastRows { get; private set; } = [];

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Answers Findings.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>Findings.</returns>
        public Task<List<StaffImportFindingResult>> CheckRowsAsync(IReadOnlyList<StaffImportRowDTO> rows)
        {
            LastRows = rows;
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Findings);
        }

        /// <summary>Answers Commit.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>Commit.</returns>
        public Task<StaffImportOutcomeResult> CommitRowsAsync(IReadOnlyList<StaffImportRowDTO> rows)
        {
            LastRows = rows;
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Commit);
        }
    }

    /// <summary>
    /// A hand-written fake of IDashboardRepository.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the counts.</summary>
        public DashboardResult Counts { get; set; } = new() { CurrentStaff = 12, SignInStaff = 3, Documents = 4, DocumentsExpiring = 1, JobRoles = 9 };

        /// <summary>Gets or sets a value indicating whether the read throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Answers Counts.</summary>
        /// <returns>Counts.</returns>
        public Task<DashboardResult> GetDashboardAsync()
        {
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Counts);
        }
    }

    /// <summary>
    /// A hand-written fake of IJobRoleRepository for the Import Staff template: GetOptionsAsync answers two roles; the other members are not used.
    /// </summary>
    public sealed class FakeStaffJobRoleRepository: IJobRoleRepository
    {
        /// <summary>Answers an empty page (not used).</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<JobRoleResult>> GetListAsync(JobRoleQueryDTO query)
        {
            return Task.FromResult(new PagedResult<JobRoleResult>());
        }

        /// <summary>Answers null (not used).</summary>
        /// <param name="id">The role.</param>
        /// <returns>Null.</returns>
        public Task<JobRoleResult?> GetByIdAsync(int id)
        {
            return Task.FromResult<JobRoleResult?>(null);
        }

        /// <summary>Answers two active roles.</summary>
        /// <returns>Two roles.</returns>
        public Task<List<JobRoleOptionResult>> GetOptionsAsync()
        {
            return Task.FromResult<List<JobRoleOptionResult>>([new JobRoleOptionResult { Id = 1, Name = "Teacher", CategoryName = "Faculty / Professional" }, new JobRoleOptionResult { Id = 2, Name = "Nurse", CategoryName = "Clinical" }]);
        }

        /// <summary>Answers no categories (not used).</summary>
        /// <returns>No categories.</returns>
        public Task<List<JobRoleCategoryResult>> GetCategoriesAsync()
        {
            return Task.FromResult<List<JobRoleCategoryResult>>([]);
        }

        /// <summary>Answers 0 (not used).</summary>
        /// <param name="input">The body.</param>
        /// <returns>0.</returns>
        public Task<int> AddAsync(JobRoleBaseDTO input)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers 0 (not used).</summary>
        /// <param name="input">The body.</param>
        /// <returns>0.</returns>
        public Task<int> UpdateAsync(JobRoleDTO input)
        {
            return Task.FromResult(0);
        }

        /// <summary>Answers 0 (not used).</summary>
        /// <param name="id">The role.</param>
        /// <returns>0.</returns>
        public Task<int> DeleteAsync(int id)
        {
            return Task.FromResult(0);
        }
    }
}
