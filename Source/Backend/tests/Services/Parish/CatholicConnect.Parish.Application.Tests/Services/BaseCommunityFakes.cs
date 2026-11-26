namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IBaseCommunityRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeBaseCommunityRepository: IBaseCommunityRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<BaseCommunityListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the community answered by GetByIdAsync.</summary>
        public BaseCommunityResult? Community { get; set; } = new();

        /// <summary>Gets or sets the families answered by GetFamiliesAsync.</summary>
        public PagedResult<BaseCommunityFamilyResult> Families { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetMembersAsync.</summary>
        public PagedResult<BaseCommunityMemberResult> Members { get; set; } = new();

        /// <summary>Gets or sets the heads answered by GetPresidentsAsync.</summary>
        public List<PersonSearchResult> Presidents { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public BaseCommunitySaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<BaseCommunityListResult>> GetListAsync(BaseCommunityQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured community.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured community.</returns>
        public Task<BaseCommunityResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Community);
        }

        /// <summary>Records the query and returns the configured families page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<BaseCommunityFamilyResult>> GetFamiliesAsync(BaseCommunityFamilyQueryDTO query)
        {
            Record(nameof(GetFamiliesAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Families);
        }

        /// <summary>Records the query and returns the configured members page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<BaseCommunityMemberResult>> GetMembersAsync(BaseCommunityMemberQueryDTO query)
        {
            Record(nameof(GetMembersAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the identifier and returns the configured heads.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured heads.</returns>
        public Task<List<PersonSearchResult>> GetPresidentsAsync(int id)
        {
            Record(nameof(GetPresidentsAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Presidents);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<BaseCommunitySaveResult> AddAsync(BaseCommunityDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<BaseCommunitySaveResult> UpdateAsync(BaseCommunityUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<BaseCommunitySaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IParishProgramRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeParishProgramRepository: IParishProgramRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<ParishProgramListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the program answered by GetByIdAsync.</summary>
        public ParishProgramResult? Program { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public ParishProgramSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ParishProgramListResult>> GetListAsync(ParishProgramQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured program.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured program.</returns>
        public Task<ParishProgramResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Program);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProgramSaveResult> AddAsync(ParishProgramDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProgramSaveResult> UpdateAsync(ParishProgramUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProgramSaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
}
