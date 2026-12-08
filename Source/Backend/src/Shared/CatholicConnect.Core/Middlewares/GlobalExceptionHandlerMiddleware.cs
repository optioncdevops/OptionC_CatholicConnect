namespace CatholicConnect.Core.Middlewares
{
    /// <summary>
    /// Middleware that catches unhandled exceptions from the rest of the pipeline, logs them and returns a JSON 500 response.
    /// The exception message is not sent to the client; the response carries the trace identifier instead. A request the server refuses as a client error
    /// (BadHttpRequestException, for example a body over the [RequestSizeLimit] of the action) answers its own 4xx status instead, logged as a warning.
    /// </summary>
    public partial class GlobalExceptionHandlerMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlerMiddleware> logger)
    {
        /// <summary>
        /// Runs the rest of the pipeline and converts any unhandled exception into a JSON error response.
        /// </summary>
        /// <param name="context">Current HTTP context.</param>
        /// <returns>A task that completes when the request has been processed.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            try
            {
                await next(context);
            }
            catch (BadHttpRequestException exception) when (exception.StatusCode is >= StatusCodes.Status400BadRequest and < StatusCodes.Status500InternalServerError && !context.Response.HasStarted)
            {
                LogBadRequest(exception.StatusCode, exception.Message, context.TraceIdentifier);

                context.Response.StatusCode = exception.StatusCode;
                await context.Response.WriteAsJsonAsync(new ResultArgs
                {
                    StatusCode = exception.StatusCode,
                    StatusMessage = exception.StatusCode == ErrorCodes.PayloadTooLarge ? ErrorMessages.RequestTooLarge : ErrorMessages.BadRequest,
                    TraceId = context.TraceIdentifier
                });
            }
            catch (Exception exception)
            {
                LogUnhandledException(exception, context.TraceIdentifier);

                if (context.Response.HasStarted)
                {
                    throw;
                }

                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new ResultArgs
                {
                    StatusCode = ErrorCodes.InternalServerError,
                    StatusMessage = ErrorMessages.InternalServerError,
                    TraceId = context.TraceIdentifier
                });
            }
        }

        [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for request {TraceId}")]
        private partial void LogUnhandledException(Exception exception, string traceId);

        /// <summary>
        /// Logs a request refused as a client error (no stack trace: the cause is the request, not the server).
        /// </summary>
        /// <param name="statusCode">The 4xx status the request answers.</param>
        /// <param name="reason">The server's reason, for example the body size limit.</param>
        /// <param name="traceId">The trace identifier of the request.</param>
        [LoggerMessage(Level = LogLevel.Warning, Message = "Request {TraceId} refused with {StatusCode}: {Reason}")]
        private partial void LogBadRequest(int statusCode, string reason, string traceId);
    }
}
