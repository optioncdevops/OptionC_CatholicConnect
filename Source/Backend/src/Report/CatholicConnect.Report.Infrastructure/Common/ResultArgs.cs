namespace CatholicConnect.Report.Infrastructure.Common
{
    /// <summary>
    /// Standard response envelope returned by services and sent to API clients.
    /// </summary>
    public class ResultArgs
    {
        /// <summary>
        /// Gets or sets the status code (an ErrorCodes value); defaults to Success.
        /// </summary>
        public long StatusCode { get; set; } = ErrorCodes.Success;

        /// <summary>
        /// Gets or sets the status message; defaults to the Success message.
        /// </summary>
        public string? StatusMessage { get; set; } = ErrorMessages.Success;

        /// <summary>
        /// Gets or sets the response payload.
        /// </summary>
        public object? ResultData { get; set; }

        /// <summary>
        /// Gets or sets the field-level error details.
        /// </summary>
        public IList<ErrorDetail> Errors { get; set; } = [];

        /// <summary>
        /// Gets or sets the trace identifier; a new GUID is generated for each instance.
        /// </summary>
        public string TraceId { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Gets or sets the UTC time the result was created.
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets an optional unique identifier of the affected row.
        /// </summary>
        public string? RowUniqueId { get; set; }
    }

    /// <summary>
    /// Standard response envelope with a strongly typed payload.
    /// </summary>
    /// <typeparam name="T">Type of the payload.</typeparam>
    public class ResultArgs<T>
    {
        /// <summary>
        /// Gets or sets the status code (an ErrorCodes value); defaults to Success.
        /// </summary>
        public long StatusCode { get; set; } = ErrorCodes.Success;

        /// <summary>
        /// Gets or sets the status message; defaults to the Success message.
        /// </summary>
        public string? StatusMessage { get; set; } = ErrorMessages.Success;

        /// <summary>
        /// Gets or sets the typed response payload.
        /// </summary>
        public T? ResultData { get; set; }

        /// <summary>
        /// Gets or sets the field-level error details.
        /// </summary>
        public IList<ErrorDetail> Errors { get; set; } = [];

        /// <summary>
        /// Gets or sets the trace identifier; empty by default.
        /// </summary>
        public string TraceId { get; set; } = string.Empty;
    }

    /// <summary>
    /// Describes one validation or processing error for a field.
    /// </summary>
    /// <param name="field">Name of the field the error relates to.</param>
    /// <param name="message">Error message.</param>
    public class ErrorDetail(string field, string message)
    {
        /// <summary>
        /// Gets or sets the name of the field the error relates to.
        /// </summary>
        public string Field { get; set; } = field;

        /// <summary>
        /// Gets or sets the error message.
        /// </summary>
        public string Message { get; set; } = message;
    }
}
