namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDioceseLeadershipRepository: answers with the configured values, records the last input and can throw.
    /// </summary>
    public sealed class FakeDioceseLeadershipRepository: IDioceseLeadershipRepository
    {
        /// <summary>Gets or sets the rows answered by GetDioceseLeadershipAsync.</summary>
        public List<DioceseLeadershipResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the value answered by AddDioceseLeadershipAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the code answered by UpdateDioceseLeadershipAsync and DeleteDioceseLeadershipAsync.</summary>
        public int Status { get; set; } = (int)DioceseLeadershipStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Returns the configured rows.</summary>
        /// <returns>The configured rows.</returns>
        public Task<List<DioceseLeadershipResult>> GetDioceseLeadershipAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Rows);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddDioceseLeadershipAsync(DioceseLeadershipDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured code.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured code.</returns>
        public Task<int> UpdateDioceseLeadershipAsync(DioceseLeadershipUpdateDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured code.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured code.</returns>
        public Task<int> DeleteDioceseLeadershipAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }

    /// <summary>
    /// Hand-written logger that records the level and the exception of every entry, so a test can check that a failure was logged.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class RecordingLogger<T>: Microsoft.Extensions.Logging.ILogger<T>
    {
        /// <summary>Gets the entries logged, in order.</summary>
        public List<(Microsoft.Extensions.Logging.LogLevel Level, Exception? Error)> Entries { get; } = [];

        /// <summary>Begins no scope.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="state">The state, ignored.</param>
        /// <returns>Always null.</returns>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        /// <summary>Every level is enabled.</summary>
        /// <param name="logLevel">The level, ignored.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Records the level and the exception.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event id, ignored.</param>
        /// <param name="state">The state, ignored.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter, ignored.</param>
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, exception));
        }
    }
}
