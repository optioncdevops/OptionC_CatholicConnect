namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IUserSignatureRepository: answers with the values a test sets and records the scope, the account and the stored name it was asked for.
    /// </summary>
    public sealed class FakeUserSignatureRepository: IUserSignatureRepository
    {
        /// <summary>Gets or sets the row answered by GetFileNameAsync (null: the account is not found in the scope).</summary>
        public UserSignatureFileResult? FileRow { get; set; }

        /// <summary>Gets or sets the outcome answered by SetFileNameAsync and ClearFileNameAsync.</summary>
        public UserSignatureOutcomeResult Outcome { get; set; } = new() { Result = (int)DefaultNumber.One };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls made.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the scope of the last call.</summary>
        public UserSignatureScope? ReceivedScope { get; private set; }

        /// <summary>Gets the account identifier of the last call.</summary>
        public int? ReceivedId { get; private set; }

        /// <summary>Gets the stored file name received by the last SetFileNameAsync call.</summary>
        public string? ReceivedFileName { get; private set; }

        /// <summary>Records the call and answers <see cref="FileRow"/>.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <returns>The row set by the test.</returns>
        public Task<UserSignatureFileResult?> GetFileNameAsync(UserSignatureScope scope, int id)
        {
            Record(scope, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileRow);
        }

        /// <summary>Records the call and the stored name and answers <see cref="Outcome"/>.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome set by the test.</returns>
        public Task<UserSignatureOutcomeResult> SetFileNameAsync(UserSignatureScope scope, int id, string fileName)
        {
            Record(scope, id);
            ReceivedFileName = fileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and answers <see cref="Outcome"/>.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <returns>The outcome set by the test.</returns>
        public Task<UserSignatureOutcomeResult> ClearFileNameAsync(UserSignatureScope scope, int id)
        {
            Record(scope, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts the call and keeps its scope and account.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        private void Record(UserSignatureScope scope, int id)
        {
            Calls++;
            ReceivedScope = scope;
            ReceivedId = id;
        }
    }

    /// <summary>
    /// Hand-written ILogger that keeps every entry written through it: the level, the message template (the event name AppLogger gives) and the exception.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class RecordingLogger<T>: ILogger<T>
    {
        /// <summary>Gets the entries written, in order.</summary>
        public List<(LogLevel Level, string? Template, Exception? Exception)> Entries { get; } = [];

        /// <summary>Starts no scope.</summary>
        /// <typeparam name="TState">The scope state type.</typeparam>
        /// <param name="state">The scope state.</param>
        /// <returns>Null: scopes are not recorded.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>Every level is enabled.</summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Records an entry.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event; AppLogger names it with the message template.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, eventId.Name, exception));
        }
    }
}
