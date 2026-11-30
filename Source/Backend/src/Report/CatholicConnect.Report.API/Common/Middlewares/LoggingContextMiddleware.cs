namespace CatholicConnect.Report.API.Common.Middlewares
{
    /// <summary>
    /// Adds UserId and ActionName (the request path) to every log event of the request, so the audit-log table can show who did what.
    /// Register it after authentication so the user is known.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    public class LoggingContextMiddleware(RequestDelegate next)
    {
        /// <summary>
        /// Pushes the log properties and runs the rest of the pipeline.
        /// </summary>
        /// <param name="context">Current HTTP context.</param>
        /// <returns>A task that completes when the request has been processed.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            string userId = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirst(SessionField.UserId)?.Value ?? context.User.Identity.Name ?? LogProperty.AnonymousUser
                : LogProperty.AnonymousUser;

            using (LogContext.PushProperty(LogProperty.UserId, userId))
            using (LogContext.PushProperty(LogProperty.ActionName, context.Request.Path.Value))
            {
                await next(context);
            }
        }
    }
}
