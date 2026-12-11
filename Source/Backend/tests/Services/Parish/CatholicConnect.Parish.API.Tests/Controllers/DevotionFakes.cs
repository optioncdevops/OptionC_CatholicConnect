namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IRosaryService: answers with the configured ResultArgs and records its name.
    /// </summary>
    public sealed class FakeRosaryService: IRosaryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetRosaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRosaryAsync()
        {
            Calls.Add(nameof(GetRosaryAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of INovenaService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeNovenaService: INovenaService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetNovenasAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNovenasAsync(NovenaQueryDTO query)
        {
            return Record(nameof(GetNovenasAsync), query);
        }

        /// <summary>Records JoinAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> JoinAsync(NovenaJoinDTO input)
        {
            return Record(nameof(JoinAsync), input);
        }

        /// <summary>Records CheckDayAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckDayAsync(NovenaDayDTO input)
        {
            return Record(nameof(CheckDayAsync), input);
        }

        /// <summary>Records UpdateJoinAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateJoinAsync(NovenaJoinDTO input)
        {
            return Record(nameof(UpdateJoinAsync), input);
        }

        /// <summary>Records LeaveAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> LeaveAsync(int id)
        {
            return Record(nameof(LeaveAsync), id);
        }
    }
}
