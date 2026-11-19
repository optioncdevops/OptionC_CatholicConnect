namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory IEventTreeRepository: answers the configured events and trees, records the calls and can throw.
    /// </summary>
    public sealed class FakeEventTreeRepository: IEventTreeRepository
    {
        /// <summary>Gets or sets the events of both pickers.</summary>
        public List<EventTreeEventResult> Events { get; set; } = [];

        /// <summary>Gets or sets the tree of both reads, or null for an event the caller may not see.</summary>
        public EventTreeResult? Tree { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Returns the configured events.</summary>
        /// <returns>The events.</returns>
        public Task<List<EventTreeEventResult>> GetInvitedEventsAsync()
        {
            Seen(nameof(GetInvitedEventsAsync));
            return Task.FromResult(Events);
        }

        /// <summary>Returns the configured tree.</summary>
        /// <param name="key">The event.</param>
        /// <returns>The tree.</returns>
        public Task<EventTreeResult?> GetInvitedTreeAsync(EventTreeKeyDTO key)
        {
            Seen(nameof(GetInvitedTreeAsync));
            return Task.FromResult(Tree);
        }

        /// <summary>Returns the configured events.</summary>
        /// <returns>The events.</returns>
        public Task<List<EventTreeEventResult>> GetGivingTreeEventsAsync()
        {
            Seen(nameof(GetGivingTreeEventsAsync));
            return Task.FromResult(Events);
        }

        /// <summary>Returns the configured tree.</summary>
        /// <param name="key">The event.</param>
        /// <returns>The tree.</returns>
        public Task<EventTreeResult?> GetGivingTreeAsync(EventTreeKeyDTO key)
        {
            Seen(nameof(GetGivingTreeAsync));
            return Task.FromResult(Tree);
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        private void Seen(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
