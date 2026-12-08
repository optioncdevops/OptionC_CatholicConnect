namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPersonSearchRepository: answers with the page a test sets and records what it was asked.
    /// </summary>
    public sealed class FakePersonSearchRepository: IPersonSearchRepository
    {
        /// <summary>Gets or sets the page answered by SearchPeopleAsync.</summary>
        public PagedResult<PersonSearchResult> People { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PersonSearchResult>> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(People);
        }
    }
}
