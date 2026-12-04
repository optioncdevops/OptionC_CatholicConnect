namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IParticipantDirectoryService: answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeParticipantDirectoryService: FakeTicketingService, IParticipantDirectoryService
    {
        /// <summary>Records GetParticipantListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParticipantListAsync(ParticipantDirectoryQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetParticipantListAsync), 0, 0);
        }
    }
}
