namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of INotificationRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeNotificationRepository: INotificationRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<NotificationResult> Page { get; set; } = new();

        /// <summary>Gets or sets the summary answered by GetSummaryAsync.</summary>
        public NotificationSummaryResult Summary { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by MarkReadAsync and DeleteAsync.</summary>
        public NotificationSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query or identifier received (null for a mark-all).</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<NotificationResult>> GetListAsync(NotificationQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured summary.</summary>
        /// <returns>The configured summary.</returns>
        public Task<NotificationSummaryResult> GetSummaryAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NotificationSaveResult> MarkReadAsync(int? id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NotificationSaveResult> DeleteAsync(int id)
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
    /// Hand-written fake of ISacramentRequestRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeSacramentRequestRepository: ISacramentRequestRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<SacramentRequestResult> Page { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetMyListAsync.</summary>
        public PagedResult<MySacramentRequestResult> MyPage { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by AddAsync and DecideAsync.</summary>
        public SacramentRequestSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the register of the last add.</summary>
        public SacramentRequestKind? ReceivedKind { get; private set; }

        /// <summary>Gets the decision of the last decide.</summary>
        public SacramentRequestState? ReceivedState { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SacramentRequestResult>> GetListAsync(SacramentRequestQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured page of the caller's own requests.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MySacramentRequestResult>> GetMyListAsync(SacramentRequestQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(MyPage);
        }

        /// <summary>Records the register and the form and returns the configured outcome.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentRequestSaveResult> AddAsync(SacramentRequestKind kind, SacramentRequestDTO input)
        {
            ReceivedKind = kind;
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and the decision and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="state">The decision.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentRequestSaveResult> DecideAsync(SacramentRequestDecisionDTO input, SacramentRequestState state)
        {
            ReceivedState = state;
            Record(input);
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
    /// Hand-written fake of ISacramentApplicationRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeSacramentApplicationRepository: ISacramentApplicationRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync and GetMyListAsync.</summary>
        public PagedResult<SacramentApplicationResult> Page { get; set; } = new();

        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public SacramentApplicationOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by AddAsync and DecideAsync.</summary>
        public SacramentApplicationSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last query or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the decision of the last decide.</summary>
        public SacramentApplicationState? ReceivedState { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SacramentApplicationResult>> GetListAsync(SacramentApplicationQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SacramentApplicationResult>> GetMyListAsync(SacramentApplicationQueryDTO query)
        {
            Record(nameof(GetMyListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured options.</summary>
        /// <returns>The configured options.</returns>
        public Task<SacramentApplicationOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentApplicationSaveResult> AddAsync(SacramentApplicationDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and the decision and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="state">The decision.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentApplicationSaveResult> DecideAsync(SacramentApplicationDecisionDTO input, SacramentApplicationState state)
        {
            ReceivedState = state;
            Record(nameof(DecideAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call and keeps its argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
}
