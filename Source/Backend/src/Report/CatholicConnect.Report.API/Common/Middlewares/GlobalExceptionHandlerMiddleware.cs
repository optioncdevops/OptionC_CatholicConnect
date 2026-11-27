namespace CatholicConnect.Report.API.Common.Middlewares
{
    /// <summary>
    /// Middleware that catches unhandled exceptions from the rest of the pipeline, logs them and returns a JSON 500 response.
    /// The exception message is not sent to the client; the response carries the trace identifier instead.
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
    }
}
