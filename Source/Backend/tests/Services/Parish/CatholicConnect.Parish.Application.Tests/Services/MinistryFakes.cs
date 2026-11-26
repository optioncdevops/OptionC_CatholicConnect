namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMinistryRepository: configured answers, a throw switch and a record of the calls and the kind.
    /// </summary>
    public sealed class FakeMinistryRepository: IMinistryRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<MinistryListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the ministry answered by GetByIdAsync.</summary>
        public MinistryResult? Ministry { get; set; } = new();

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public MinistryOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the members answered by GetMembersAsync.</summary>
        public PagedResult<MinistryMemberResult> Members { get; set; } = new();

        /// <summary>Gets or sets the member answered by GetMemberByIdAsync.</summary>
        public MinistryMemberResult? Member { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public MinistrySaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the kind of the last call.</summary>
        public MinistryKind? ReceivedKind { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MinistryListResult>> GetListAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            Record(nameof(GetListAsync), kind, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured ministry.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured ministry.</returns>
        public Task<MinistryResult?> GetByIdAsync(MinistryKind kind, int id)
        {
            Record(nameof(GetByIdAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Ministry);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The configured lists.</returns>
        public Task<MinistryOptionsResult> GetOptionsAsync(MinistryKind kind)
        {
            Record(nameof(GetOptionsAsync), kind, null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MinistrySaveResult> AddAsync(MinistryKind kind, MinistryDTO input)
        {
            Record(nameof(AddAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MinistrySaveResult> UpdateAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            Record(nameof(UpdateAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MinistrySaveResult> DeleteAsync(MinistryKind kind, int id)
        {
            Record(nameof(DeleteAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the query and returns the configured members page.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MinistryMemberResult>> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query)
        {
            Record(nameof(GetMembersAsync), kind, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the identifier and returns the configured member.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured member.</returns>
        public Task<MinistryMemberResult?> GetMemberByIdAsync(MinistryKind kind, int id)
        {
            Record(nameof(GetMemberByIdAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Member);
        }

        /// <summary>Records the dialog values and returns the configured outcome.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MinistrySaveResult> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input)
        {
            Record(nameof(AddMemberAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the dialog values and returns the configured outcome.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MinistrySaveResult> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input)
        {
            Record(nameof(UpdateMemberAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MinistrySaveResult> DeleteMemberAsync(MinistryKind kind, int id)
        {
            Record(nameof(DeleteMemberAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The kind.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, MinistryKind kind, object? argument)
        {
            Calls.Add(name);
            ReceivedKind = kind;
            ReceivedArgument = argument;
        }
    }
}
