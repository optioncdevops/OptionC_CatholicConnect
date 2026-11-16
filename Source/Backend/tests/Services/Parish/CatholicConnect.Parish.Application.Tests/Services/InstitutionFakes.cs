namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IInstitutionRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeInstitutionRepository: IInstitutionRepository
    {
        /// <summary>Gets or sets the page answered by GetInstitutionListAsync.</summary>
        public PagedResult<InstitutionListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the institution answered by GetInstitutionByIdAsync.</summary>
        public InstitutionResult? Institution { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public InstitutionOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public InstitutionSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<InstitutionListResult>> GetInstitutionListAsync(InstitutionQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured institution.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured institution.</returns>
        public Task<InstitutionResult?> GetInstitutionByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Institution);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<InstitutionOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionSaveResult> AddInstitutionAsync(InstitutionDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionSaveResult> UpdateInstitutionAsync(InstitutionUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionSaveResult> DeleteInstitutionAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionMemberRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeInstitutionMemberRepository: IInstitutionMemberRepository
    {
        /// <summary>Gets or sets the rows answered by GetMembersAsync.</summary>
        public List<InstitutionMemberResult> Members { get; set; } = [];

        /// <summary>Gets or sets the row answered by GetMemberByIdAsync.</summary>
        public InstitutionMemberResult? Member { get; set; }

        /// <summary>Gets or sets the page answered by SearchPeopleAsync.</summary>
        public PagedResult<PersonSearchResult> People { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public InstitutionMemberSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the institution and returns the configured rows.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The configured rows.</returns>
        public Task<List<InstitutionMemberResult>> GetMembersAsync(int institutionId)
        {
            Record(institutionId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the identifier and returns the configured row.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured row.</returns>
        public Task<InstitutionMemberResult?> GetMemberByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Member);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PersonSearchResult>> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(People);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionMemberSaveResult> AddMemberAsync(InstitutionMemberDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionMemberSaveResult> UpdateMemberAsync(InstitutionMemberUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionMemberSaveResult> DeleteMemberAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }
}
