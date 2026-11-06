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

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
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
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
        }
    }
}
