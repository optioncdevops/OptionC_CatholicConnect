namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Serilog sink that keeps every event in memory so a test can assert the properties a middleware or controller added.
    /// </summary>
    public sealed class ListSink: ILogEventSink
    {
        /// <summary>
        /// Gets the events written so far, oldest first.
        /// </summary>
        public List<LogEvent> Events { get; } = [];

        /// <summary>
        /// Stores a log event so a test can read it back.
        /// </summary>
        /// <param name="logEvent">The event written by Serilog.</param>
        public void Emit(LogEvent logEvent)
        {
            Events.Add(logEvent);
        }

        /// <summary>
        /// Reads a scalar property of an event as text.
        /// </summary>
        /// <param name="logEvent">Event to read.</param>
        /// <param name="name">Property name.</param>
        /// <returns>The property value as text, or null when the event has no such property.</returns>
        public static string? Property(LogEvent logEvent, string name)
        {
            ArgumentNullException.ThrowIfNull(logEvent);
            return logEvent.Properties.TryGetValue(name, out var value) && value is ScalarValue scalar ? scalar.Value?.ToString() : null;
        }
    }
}
