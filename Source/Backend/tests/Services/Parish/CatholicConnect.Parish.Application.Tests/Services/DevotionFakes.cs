namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IRosaryRepository: returns a small Rosary, or throws when configured.
    /// </summary>
    public sealed class FakeRosaryRepository: IRosaryRepository
    {
        /// <summary>Gets or sets a value indicating whether the method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetRosaryAsync.</summary>
        /// <returns>One mystery and one prayer.</returns>
        public Task<RosaryResult> GetRosaryAsync()
        {
            Calls.Add(nameof(GetRosaryAsync));
            return Throws
                ? throw new InvalidOperationException("boom")
                : Task.FromResult(new RosaryResult { Mysteries = [new RosaryMysteryResult { SetNo = 1, Position = 1 }], Prayers = [new RosaryPrayerResult { Code = "HailMary" }] });
        }
    }

    /// <summary>
    /// Hand-written fake of INovenaRepository: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakeNovenaRepository: INovenaRepository
    {
        /// <summary>Gets or sets the outcome of the join, the check, the update and the leave.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, T value)
        {
            Calls.Add(name);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(value);
        }

        /// <summary>Records GetNovenasAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One novena.</returns>
        public Task<PagedResult<NovenaResult>> GetNovenasAsync(NovenaQueryDTO query)
        {
            return Record(nameof(GetNovenasAsync), new PagedResult<NovenaResult> { Items = [new NovenaResult { Id = 1, CheckedDays = [1, 2] }], TotalCount = 1 });
        }

        /// <summary>Records JoinAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NovenaSaveResult> JoinAsync(NovenaJoinDTO input)
        {
            return Record(nameof(JoinAsync), new NovenaSaveResult { Result = Outcome });
        }

        /// <summary>Records CheckDayAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NovenaSaveResult> CheckDayAsync(NovenaDayDTO input)
        {
            return Record(nameof(CheckDayAsync), new NovenaSaveResult { Result = Outcome });
        }

        /// <summary>Records UpdateJoinAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NovenaSaveResult> UpdateJoinAsync(NovenaJoinDTO input)
        {
            return Record(nameof(UpdateJoinAsync), new NovenaSaveResult { Result = Outcome });
        }

        /// <summary>Records LeaveAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NovenaSaveResult> LeaveAsync(int id)
        {
            return Record(nameof(LeaveAsync), new NovenaSaveResult { Result = Outcome });
        }
    }
}
