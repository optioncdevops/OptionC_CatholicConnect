namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMinistryGroupService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMinistryGroupService: RecordingFake, IMinistryGroupService
    {
        /// <summary>Records GetMyGroupsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyGroupsAsync(MinistryGroupQueryDTO query)
        {
            return Record(nameof(GetMyGroupsAsync), query);
        }

        /// <summary>Records GetGroupAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupAsync(int id)
        {
            return Record(nameof(GetGroupAsync), id);
        }

        /// <summary>Records GetMembersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMembersAsync(MinistryGroupDetailQueryDTO query)
        {
            return Record(nameof(GetMembersAsync), query);
        }

        /// <summary>Records GetActivitiesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivitiesAsync(MinistryGroupDetailQueryDTO query)
        {
            return Record(nameof(GetActivitiesAsync), query);
        }

        /// <summary>Records GetMeetingsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingsAsync(MinistryGroupDetailQueryDTO query)
        {
            return Record(nameof(GetMeetingsAsync), query);
        }
    }
}
