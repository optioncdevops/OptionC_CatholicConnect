namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of EventTreeController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeEventTreeService: RecordingFake, IEventTreeService
    {
        /// <summary>Records GetInvitedEventsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInvitedEventsAsync()
        {
            return Record(nameof(GetInvitedEventsAsync));
        }

        /// <summary>Records GetInvitedTreeAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInvitedTreeAsync(EventTreeKeyDTO key)
        {
            return Record(nameof(GetInvitedTreeAsync), key);
        }

        /// <summary>Records GetGivingTreeEventsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGivingTreeEventsAsync()
        {
            return Record(nameof(GetGivingTreeEventsAsync));
        }

        /// <summary>Records GetGivingTreeAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGivingTreeAsync(EventTreeKeyDTO key)
        {
            return Record(nameof(GetGivingTreeAsync), key);
        }
    }
}
