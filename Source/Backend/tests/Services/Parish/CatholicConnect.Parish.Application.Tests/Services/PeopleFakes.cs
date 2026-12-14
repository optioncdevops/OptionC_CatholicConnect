namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IFamilyRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeFamilyRepository: IFamilyRepository
    {
        /// <summary>Gets or sets the page answered by GetFamilyListAsync.</summary>
        public PagedResult<FamilyBaseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the family answered by GetFamilyByIdAsync.</summary>
        public FamilyDetailResult? Family { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public FamilyOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetHouseholdsAsync.</summary>
        public PagedResult<FamilyHouseholdResult> Households { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update, delete and bulk update methods.</summary>
        public FamilySaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<FamilyBaseResult>> GetFamilyListAsync(FamilyQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured family.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured family.</returns>
        public Task<FamilyDetailResult?> GetFamilyByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Family);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<FamilyOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the query and returns the configured household page.</summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The configured household page.</returns>
        public Task<PagedResult<FamilyHouseholdResult>> GetHouseholdsAsync(FamilyHouseholdQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Households);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilySaveResult> AddFamilyAsync(FamilyDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilySaveResult> UpdateFamilyAsync(FamilyUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilySaveResult> DeleteFamilyAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilySaveResult> BulkUpdateAsync(FamilyBulkUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IFamilyHeadRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeFamilyHeadRepository: IFamilyHeadRepository
    {
        /// <summary>Gets or sets the members answered by GetCandidatesAsync.</summary>
        public List<FamilyHeadCandidateResult> Candidates { get; set; } = [];

        /// <summary>Gets or sets the head changes answered by GetHistoryAsync.</summary>
        public List<FamilyHeadHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the page answered by GetIssuesAsync.</summary>
        public PagedResult<FamilyHeadIssueResult> Issues { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by ChangeHeadAsync.</summary>
        public FamilyHeadSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last identifier, query or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the family and returns the configured members.</summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The configured members.</returns>
        public Task<List<FamilyHeadCandidateResult>> GetCandidatesAsync(int familyId)
        {
            Calls++;
            ReceivedArgument = familyId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Candidates);
        }

        /// <summary>Records the family and returns the configured head changes.</summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The configured head changes.</returns>
        public Task<List<FamilyHeadHistoryResult>> GetHistoryAsync(int familyId)
        {
            Calls++;
            ReceivedArgument = familyId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(History);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<FamilyHeadIssueResult>> GetIssuesAsync(FamilyHeadIssueQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Issues);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilyHeadSaveResult> ChangeHeadAsync(FamilyHeadChangeDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberRepository: answers with the values a test sets and records what it was asked, the stored photo name of a save included.
    /// </summary>
    public sealed class FakeMemberRepository: IMemberRepository
    {
        /// <summary>Gets or sets the page answered by GetMemberListAsync.</summary>
        public PagedResult<MemberBaseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetArchivedListAsync.</summary>
        public PagedResult<ArchivedMemberResult> ArchivedPage { get; set; } = new();

        /// <summary>Gets or sets the member answered by GetMemberByIdAsync.</summary>
        public MemberDetailResult? Member { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public MemberOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, delete, archive and restore methods.</summary>
        public MemberSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the stored photo name received by the last add or update call.</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MemberBaseResult>> GetMemberListAsync(MemberQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured archived page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured archived page.</returns>
        public Task<PagedResult<ArchivedMemberResult>> GetArchivedListAsync(MemberQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ArchivedPage);
        }

        /// <summary>Records the identifier and returns the configured member.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured member.</returns>
        public Task<MemberDetailResult?> GetMemberByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Member);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<MemberOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFileName);
        }

        /// <summary>Records the form and the photo name and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The stored photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberSaveResult> AddMemberAsync(MemberDTO input, string? photoFileName)
        {
            Calls++;
            ReceivedArgument = input;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and the photo name and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The stored photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberSaveResult> UpdateMemberAsync(MemberUpdateDTO input, string? photoFileName)
        {
            Calls++;
            ReceivedArgument = input;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberSaveResult> DeleteMemberAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberSaveResult> ArchiveMemberAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberSaveResult> RestoreMemberAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberNoteRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeMemberNoteRepository: IMemberNoteRepository
    {
        /// <summary>Gets or sets the notes answered by GetNotesAsync.</summary>
        public List<MemberNoteResult> Notes { get; set; } = [];

        /// <summary>Gets or sets the note answered by GetNoteByIdAsync.</summary>
        public MemberNoteResult? Note { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public MemberNoteSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the member and returns the configured notes.</summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The configured notes.</returns>
        public Task<List<MemberNoteResult>> GetNotesAsync(int memberId)
        {
            Calls++;
            ReceivedArgument = memberId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Notes);
        }

        /// <summary>Records the identifier and returns the configured note.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured note.</returns>
        public Task<MemberNoteResult?> GetNoteByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Note);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberNoteSaveResult> AddNoteAsync(MemberNoteDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberNoteSaveResult> UpdateNoteAsync(MemberNoteUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberNoteSaveResult> DeleteNoteAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
