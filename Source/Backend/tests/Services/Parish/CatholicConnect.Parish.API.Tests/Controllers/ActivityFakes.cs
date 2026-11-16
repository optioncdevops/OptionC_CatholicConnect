namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IActivityService: every method answers with the same configured ResultArgs and records its name, parent kind and argument.
    /// </summary>
    public sealed class FakeActivityService: IActivityService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the parent kind of the last call, or null for a call without a kind.</summary>
        public ActivityParentKind? LastKind { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The parent kind, or null.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, ActivityParentKind? kind, object? argument)
        {
            Calls.Add(name);
            LastKind = kind;
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetActivitiesAsync.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivitiesAsync(ActivityParentKind kind, ActivityQueryDTO query)
        {
            return Record(nameof(GetActivitiesAsync), kind, query);
        }

        /// <summary>Records GetActivityAsync.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivityAsync(ActivityParentKind kind, int id)
        {
            return Record(nameof(GetActivityAsync), kind, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="parentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(ActivityParentKind kind, int? parentId)
        {
            return Record(nameof(GetOptionsAsync), kind, parentId);
        }

        /// <summary>Records GetCalendarAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCalendarAsync(ActivityCalendarQueryDTO query)
        {
            return Record(nameof(GetCalendarAsync), null, query);
        }

        /// <summary>Records AddActivityAsync.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddActivityAsync(ActivityParentKind kind, ActivityDTO input)
        {
            return Record(nameof(AddActivityAsync), kind, input);
        }

        /// <summary>Records UpdateActivityAsync.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateActivityAsync(ActivityParentKind kind, ActivityUpdateDTO input)
        {
            return Record(nameof(UpdateActivityAsync), kind, input);
        }

        /// <summary>Records DeleteActivityAsync.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteActivityAsync(ActivityParentKind kind, int id)
        {
            return Record(nameof(DeleteActivityAsync), kind, id);
        }
    }
}
