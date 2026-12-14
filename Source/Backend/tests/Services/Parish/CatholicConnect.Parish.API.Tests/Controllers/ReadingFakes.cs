namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IReadingService: answers with the configured ResultArgs and records its name.
    /// </summary>
    public sealed class FakeReadingService: IReadingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetTodayAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTodayAsync()
        {
            Calls.Add(nameof(GetTodayAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetByDateAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByDateAsync(ReadingQueryDTO query)
        {
            Calls.Add(nameof(GetByDateAsync));
            LastQuery = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SyncAsync.</summary>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SyncAsync(CancellationToken cancellationToken)
        {
            Calls.Add(nameof(SyncAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Gets the last query of GetByDateAsync.</summary>
        public ReadingQueryDTO? LastQuery { get; private set; }
    }

    /// <summary>
    /// Hand-written fake of IReadingPlanService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeReadingPlanService: IReadingPlanService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetPlanAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPlanAsync()
        {
            Calls.Add(nameof(GetPlanAsync));
            LastArgument = null;
            return Task.FromResult(Answer);
        }

        /// <summary>Records CheckItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckItemAsync(ReadingPlanItemDTO input)
        {
            Calls.Add(nameof(CheckItemAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
