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

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add(new LogEntry(logLevel, exception, formatter(state, exception)));
        }
    }
}
