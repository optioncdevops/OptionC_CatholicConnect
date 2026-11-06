namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// One entry written to a <see cref="CapturingLogger{T}"/>.
    /// </summary>
    /// <param name="Level">Log level of the entry.</param>
    /// <param name="Exception">Exception attached to the entry, if any.</param>
    /// <param name="Message">Formatted message text.</param>
    public sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

    /// <summary>
    /// Logger that keeps every entry in memory so a test can assert what was logged.
    /// </summary>
    /// <typeparam name="T">Category type of the logger.</typeparam>
    public sealed class CapturingLogger<T>: ILogger<T>
    {
        /// <summary>
        /// Gets the entries written so far, oldest first.
        /// </summary>
        public List<LogEntry> Entries { get; } = [];

        /// <summary>
        /// Starts a logical scope; this test logger keeps no scopes.
        /// </summary>
        /// <typeparam name="TState">Type of the scope state.</typeparam>
        /// <param name="state">The scope state, ignored.</param>
        /// <returns>Always null: no scope is created.</returns>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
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
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add(new LogEntry(logLevel, exception, formatter(state, exception)));
        }
    }
}
