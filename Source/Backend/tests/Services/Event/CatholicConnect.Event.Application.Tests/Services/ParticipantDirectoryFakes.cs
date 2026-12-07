namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParticipantDirectoryRepository: answers with the page a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeParticipantDirectoryRepository: IParticipantDirectoryRepository
    {
        /// <summary>Gets or sets the page answered by GetParticipantListAsync.</summary>
        public PagedResult<ParticipantDirectoryResult> Participants { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public ParticipantDirectoryQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ParticipantDirectoryResult>> GetParticipantListAsync(ParticipantDirectoryQueryDTO query)
        {
            CallNames.Add(nameof(GetParticipantListAsync));
            ReceivedQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Participants);
        }
    }
}
