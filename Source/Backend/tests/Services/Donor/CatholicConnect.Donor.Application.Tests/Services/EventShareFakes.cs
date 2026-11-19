namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// An ILogger that keeps every formatted message, so a test can prove what is and is not written to the log (no token, no address).
    /// </summary>
    /// <typeparam name="T">The category.</typeparam>
    public sealed class RecordingLogger<T>: ILogger<T>
    {
        /// <summary>Gets the formatted messages, in order.</summary>
        public List<string> Messages { get; } = [];

        /// <summary>Begins no scope.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="state">The state.</param>
        /// <returns>Null.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>Every level is enabled.</summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>True.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Keeps the formatted message.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Messages.Add(formatter(state, exception));
        }
    }

    /// <summary>
    /// In-memory IEventShareRepository: answers the configured outcomes and rows, records every input (the links saved, the hashes received) and
    /// can throw.
    /// </summary>
    public sealed class FakeEventShareRepository: IEventShareRepository
    {
        /// <summary>Gets or sets the outcome code of a link save, a group share and an accept.</summary>
        public int Outcome { get; set; } = (int)EventShareOutcome.Done;

        /// <summary>Gets or sets the group picker, or null for an event the caller may not share.</summary>
        public ShareGroupPickerResult? Picker { get; set; }

        /// <summary>Gets or sets the rows of a group share.</summary>
        public List<ShareGroupRowResult> GroupRows { get; set; } = [];

        /// <summary>Gets or sets the names of a resolve, or null for a link that is not valid.</summary>
        public ShareResolveResult? Names { get; set; }

        /// <summary>Gets or sets the page of Shared Events.</summary>
        public PagedResult<GroupSharedEventResult> Shared { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the link saves received.</summary>
        public List<ShareLinkSaveDTO> Saves { get; } = [];

        /// <summary>Gets the token hashes received by a resolve or an accept.</summary>
        public List<string> Hashes { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns the configured picker.</summary>
        /// <param name="key">The event.</param>
        /// <returns>The picker.</returns>
        public Task<ShareGroupPickerResult?> GetGroupsAsync(EventShareKeyDTO key)
        {
            Seen(nameof(GetGroupsAsync), key);
            return Task.FromResult(Picker);
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<GroupSharedEventResult>> GetGroupSharedEventsAsync(GroupSharedEventQueryDTO query)
        {
            Seen(nameof(GetGroupSharedEventsAsync), query);
            return Task.FromResult(Shared);
        }

        /// <summary>Records the save and answers the configured outcome with the number of links.</summary>
        /// <param name="input">The links.</param>
        /// <returns>The outcome row.</returns>
        public Task<ShareLinkSaveResult> CreateLinksAsync(ShareLinkSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(nameof(CreateLinksAsync), input);
            Saves.Add(input);
            return Task.FromResult(new ShareLinkSaveResult { Outcome = Outcome, EventId = input.EventId, LinkCount = Outcome == (int)EventShareOutcome.Done ? input.Links.Count : 0 });
        }

        /// <summary>Answers the configured outcome and rows.</summary>
        /// <param name="input">The groups.</param>
        /// <returns>The outcome and rows.</returns>
        public Task<ShareGroupsSaveResult> ShareToGroupsAsync(ShareGroupsDTO input)
        {
            Seen(nameof(ShareToGroupsAsync), input);
            return Task.FromResult(new ShareGroupsSaveResult { Outcome = Outcome, Rows = Outcome == (int)EventShareOutcome.Done ? GroupRows : [] });
        }

        /// <summary>Records the hash and answers the configured names.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The names.</returns>
        public Task<ShareResolveResult?> ResolveAsync(string tokenHash)
        {
            Seen(nameof(ResolveAsync), tokenHash);
            Hashes.Add(tokenHash);
            return Task.FromResult(Names);
        }

        /// <summary>Records the hash and answers the configured outcome for event 27.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The outcome row.</returns>
        public Task<ShareAcceptResult> AcceptAsync(string tokenHash)
        {
            Seen(nameof(AcceptAsync), tokenHash);
            Hashes.Add(tokenHash);
            return Task.FromResult(new ShareAcceptResult { Outcome = Outcome, EventId = 27, IsJoined = true, IsReferred = true });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
