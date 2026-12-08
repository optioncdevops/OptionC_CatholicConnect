namespace CatholicConnect.JobPortal.Application.Tests.Services
{
    /// <summary>
    /// One entry written to a <see cref="RecordingLogger{T}"/>.
    /// </summary>
    /// <param name="Level">The level of the entry.</param>
    /// <param name="Exception">The exception attached to the entry, or null.</param>
    /// <param name="Message">The formatted message.</param>
    public sealed record RecordedLogEntry(LogLevel Level, Exception? Exception, string Message);

    /// <summary>
    /// An ILogger that keeps every entry (level, exception, formatted message), so a service test can prove that a failure was logged as an error.
    /// </summary>
    /// <typeparam name="T">The category.</typeparam>
    public sealed class RecordingLogger<T>: ILogger<T>
    {
        /// <summary>Gets the entries, oldest first.</summary>
        public List<RecordedLogEntry> Entries { get; } = [];

        /// <summary>Begins no scope.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="state">The state.</param>
        /// <returns>Null.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>Every level is enabled.</summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>True.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Keeps the level, the exception and the formatted message.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add(new RecordedLogEntry(logLevel, exception, formatter(state, exception)));
        }
    }
}
