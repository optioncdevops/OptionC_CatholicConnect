namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IFamilyService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFamilyService: IFamilyService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetFamilyListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyListAsync(FamilyQueryDTO query)
        {
            return Record(nameof(GetFamilyListAsync), query);
        }

        /// <summary>Records GetFamilyByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyByIdAsync(int id)
        {
            return Record(nameof(GetFamilyByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetHouseholdsAsync.</summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseholdsAsync(FamilyHouseholdQueryDTO query)
        {
            return Record(nameof(GetHouseholdsAsync), query);
        }

        /// <summary>Records AddFamilyAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddFamilyAsync(FamilyDTO input)
        {
            return Record(nameof(AddFamilyAsync), input);
        }

        /// <summary>Records UpdateFamilyAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateFamilyAsync(FamilyUpdateDTO input)
        {
            return Record(nameof(UpdateFamilyAsync), input);
        }

        /// <summary>Records DeleteFamilyAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteFamilyAsync(int id)
        {
            return Record(nameof(DeleteFamilyAsync), id);
        }

        /// <summary>Records BulkUpdateAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> BulkUpdateAsync(FamilyBulkUpdateDTO input)
        {
            return Record(nameof(BulkUpdateAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IFamilyHeadService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFamilyHeadService: IFamilyHeadService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCandidatesAsync.</summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCandidatesAsync(int familyId)
        {
            return Record(nameof(GetCandidatesAsync), familyId);
        }

        /// <summary>Records GetHistoryAsync.</summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHistoryAsync(int familyId)
        {
            return Record(nameof(GetHistoryAsync), familyId);
        }

        /// <summary>Records GetIssuesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetIssuesAsync(FamilyHeadIssueQueryDTO query)
        {
            return Record(nameof(GetIssuesAsync), query);
        }

        /// <summary>Records ChangeHeadAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeHeadAsync(FamilyHeadChangeDTO input)
        {
            return Record(nameof(ChangeHeadAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMemberService: IMemberService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMemberListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberListAsync(MemberQueryDTO query)
        {
            return Record(nameof(GetMemberListAsync), query);
        }

        /// <summary>Records GetArchivedListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetArchivedListAsync(MemberQueryDTO query)
        {
            return Record(nameof(GetArchivedListAsync), query);
        }

        /// <summary>Records GetMemberByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberByIdAsync(int id)
        {
            return Record(nameof(GetMemberByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int id)
        {
            return Record(nameof(GetPhotoAsync), id);
        }

        /// <summary>Records AddMemberAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMemberAsync(MemberDTO input)
        {
            return Record(nameof(AddMemberAsync), input);
        }

        /// <summary>Records UpdateMemberAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMemberAsync(MemberUpdateDTO input)
        {
            return Record(nameof(UpdateMemberAsync), input);
        }

        /// <summary>Records DeleteMemberAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMemberAsync(int id)
        {
            return Record(nameof(DeleteMemberAsync), id);
        }

        /// <summary>Records ArchiveMemberAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ArchiveMemberAsync(int id)
        {
            return Record(nameof(ArchiveMemberAsync), id);
        }

        /// <summary>Records RestoreMemberAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RestoreMemberAsync(int id)
        {
            return Record(nameof(RestoreMemberAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberNoteService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMemberNoteService: IMemberNoteService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetNotesAsync.</summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNotesAsync(int memberId)
        {
            return Record(nameof(GetNotesAsync), memberId);
        }

        /// <summary>Records GetNoteByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNoteByIdAsync(int id)
        {
            return Record(nameof(GetNoteByIdAsync), id);
        }

        /// <summary>Records AddNoteAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddNoteAsync(MemberNoteDTO input)
        {
            return Record(nameof(AddNoteAsync), input);
        }

        /// <summary>Records UpdateNoteAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateNoteAsync(MemberNoteUpdateDTO input)
        {
            return Record(nameof(UpdateNoteAsync), input);
        }

        /// <summary>Records DeleteNoteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteNoteAsync(int id)
        {
            return Record(nameof(DeleteNoteAsync), id);
        }
    }
}
