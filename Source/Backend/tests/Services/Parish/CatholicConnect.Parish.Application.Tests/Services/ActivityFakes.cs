namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IActivityRepository: configured answers, a throw switch and a record of the calls, the parent kind and the argument.
    /// </summary>
    public sealed class FakeActivityRepository: IActivityRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<ActivityListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the activity answered by GetByIdAsync.</summary>
        public ActivityResult? Activity { get; set; } = new();

        /// <summary>Gets or sets the lists answered by GetOptionsAsync (a live parent by default).</summary>
        public ActivityOptionsResult Options { get; set; } = new() { Parent = new ActivityParentResult { Name = "St. Mary", IsActive = true } };

        /// <summary>Gets or sets the activities answered by GetCalendarAsync.</summary>
        public List<ActivityCalendarResult> Calendar { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public ActivitySaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the parent kind of the last call, or null for a call without a kind.</summary>
        public ActivityParentKind? ReceivedKind { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ActivityListResult>> GetListAsync(ActivityParentKind kind, ActivityQueryDTO query)
        {
            Record(nameof(GetListAsync), kind, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured activity.</returns>
        public Task<ActivityResult?> GetByIdAsync(ActivityParentKind kind, int id)
        {
            Record(nameof(GetByIdAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Activity);
        }

        /// <summary>Records the parent and returns the configured lists.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="parentId">The parent.</param>
        /// <returns>The configured lists.</returns>
        public Task<ActivityOptionsResult> GetOptionsAsync(ActivityParentKind kind, int? parentId)
        {
            Record(nameof(GetOptionsAsync), kind, parentId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the range and returns the configured activities.</summary>
        /// <param name="query">The range.</param>
        /// <returns>The configured activities.</returns>
        public Task<List<ActivityCalendarResult>> GetCalendarAsync(ActivityCalendarQueryDTO query)
        {
            Record(nameof(GetCalendarAsync), null, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Calendar);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ActivitySaveResult> AddAsync(ActivityParentKind kind, ActivityDTO input)
        {
            Record(nameof(AddAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ActivitySaveResult> UpdateAsync(ActivityParentKind kind, ActivityUpdateDTO input)
        {
            Record(nameof(UpdateAsync), kind, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ActivitySaveResult> DeleteAsync(ActivityParentKind kind, int id)
        {
            Record(nameof(DeleteAsync), kind, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The parent kind, or null.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, ActivityParentKind? kind, object? argument)
        {
            Calls.Add(name);
            ReceivedKind = kind;
            ReceivedArgument = argument;
        }
    }
}
