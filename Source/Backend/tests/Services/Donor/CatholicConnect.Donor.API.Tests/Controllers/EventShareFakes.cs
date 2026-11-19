namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of EventShareController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeEventShareService: RecordingFake, IEventShareService
    {
        /// <summary>Records GetGroupsAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupsAsync(EventShareKeyDTO key)
        {
            return Record(nameof(GetGroupsAsync), key);
        }

        /// <summary>Records GetGroupSharedEventsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupSharedEventsAsync(GroupSharedEventQueryDTO query)
        {
            return Record(nameof(GetGroupSharedEventsAsync), query);
        }

        /// <summary>Records CreateLinkAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateLinkAsync(ShareLinkDTO input)
        {
            return Record(nameof(CreateLinkAsync), input);
        }

        /// <summary>Records ShareByEmailAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ShareByEmailAsync(ShareEmailDTO input)
        {
            return Record(nameof(ShareByEmailAsync), input);
        }

        /// <summary>Records ShareToGroupsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ShareToGroupsAsync(ShareGroupsDTO input)
        {
            return Record(nameof(ShareToGroupsAsync), input);
        }

        /// <summary>Records ResolveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResolveAsync(ShareTokenDTO input)
        {
            return Record(nameof(ResolveAsync), input);
        }

        /// <summary>Records AcceptAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AcceptAsync(ShareTokenDTO input)
        {
            return Record(nameof(AcceptAsync), input);
        }
    }
}
