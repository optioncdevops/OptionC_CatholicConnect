namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IActivityRepository: answers with the configured values, records the last owner kind and the last input, counts the calls and can throw.
    /// </summary>
    public sealed class FakeActivityRepository: IActivityRepository
    {
        /// <summary>Gets or sets the activity answered by GetActivityByIdAsync.</summary>
        public ActivityResult? Activity { get; set; }

        /// <summary>Gets or sets the options answered by GetActivityOptionsAsync.</summary>
        public ActivityOptionsResult Options { get; set; } = new() { Owner = new ActivityOwnerResult { Name = "Council", EstablishedOn = new DateTime(2000, 1, 1), IsActive = true } };

        /// <summary>Gets or sets the value answered by AddActivityAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateActivityAsync and DeleteActivityAsync.</summary>
        public ActivitySaveStatus Status { get; set; } = ActivitySaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the owner kind of the last call.</summary>
        public ActivityOwnerKind? LastKind { get; private set; }

        /// <summary>Gets the last input or query received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ActivitySummaryResult>> GetActivityListAsync(ActivityOwnerKind kind, ActivityQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastKind = kind;
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ActivitySummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured activity.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured activity.</returns>
        public Task<ActivityResult?> GetActivityByIdAsync(ActivityOwnerKind kind, int id)
        {
            Calls++;
            LastKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Activity);
        }

        /// <summary>Returns the configured options.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured options.</returns>
        public Task<ActivityOptionsResult> GetActivityOptionsAsync(ActivityOwnerKind kind, ActivityPersonQueryDTO query)
        {
            Calls++;
            LastKind = kind;
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddActivityAsync(ActivityOwnerKind kind, ActivityDTO input)
        {
            Calls++;
            LastKind = kind;
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured status.</returns>
        public Task<ActivitySaveStatus> UpdateActivityAsync(ActivityOwnerKind kind, ActivityUpdateDTO input)
        {
            Calls++;
            LastKind = kind;
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<ActivitySaveStatus> DeleteActivityAsync(ActivityOwnerKind kind, int id)
        {
            Calls++;
            LastKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }
}
