namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// One entry written to a <see cref="RecordingLogger{T}"/>.
    /// </summary>
    /// <param name="Level">Log level of the entry.</param>
    /// <param name="Message">The formatted message text.</param>
    /// <param name="Exception">The attached exception, or null.</param>
    internal sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

    /// <summary>
    /// Test double for <see cref="ILogger{TCategoryName}"/> that keeps every entry in a list so a test can assert on level, text and exception.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    internal sealed class RecordingLogger<T>: ILogger<T>
    {
        /// <summary>
        /// Gets the entries written so far, in order.
        /// </summary>
        public List<LogEntry> Entries { get; } = [];

        /// <summary>
        /// Starts a logical scope; this test logger keeps no scopes.
        /// </summary>
        /// <typeparam name="TState">Type of the scope state.</typeparam>
        /// <param name="state">The scope state, ignored.</param>
        /// <returns>Always null: no scope is created.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>
        /// Reports whether a level is enabled; this test logger records every level.
        /// </summary>
        /// <param name="logLevel">Level being checked.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>
        /// Records one log call as an entry holding its level, its exception and its formatted message.
        /// </summary>
        /// <typeparam name="TState">Type of the log state.</typeparam>
        /// <param name="logLevel">Level of the entry.</param>
        /// <param name="eventId">Event id of the entry, ignored.</param>
        /// <param name="state">State passed to the formatter.</param>
        /// <param name="exception">Exception of the entry, or null.</param>
        /// <param name="formatter">Builds the message from the state and the exception.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
        }
    }
}
