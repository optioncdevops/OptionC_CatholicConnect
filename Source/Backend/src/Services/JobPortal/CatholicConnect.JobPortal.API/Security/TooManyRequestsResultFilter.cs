namespace CatholicConnect.JobPortal.API.Security
{
    /// <summary>
    /// Answers HTTP 429 for a service result that carries JobPortalErrorCodes.TooManyRequests (the message rate of phase JP5, PHASE.md D5-8). The shared
    /// BaseController maps an unknown status code to 400, and the JP5 build was not allowed to change a shared project, so this Job Portal result filter sets the
    /// status of that one answer; the JSON body (StatusCode and StatusMessage from the catalog) is unchanged. Registered for every action of the Job Portal API.
    /// </summary>
    public sealed class TooManyRequestsResultFilter: IResultFilter
    {
        /// <summary>
        /// Sets the status of the answer to 429 when its ResultArgs carries JobPortalErrorCodes.TooManyRequests.
        /// </summary>
        /// <remarks>
        /// Purpose: The 429 of SendApplicantMessage and SendApplicationMessage. Request Flow: MVC pipeline -> action result -> this filter -> response.
        /// </remarks>
        /// <param name="context">The result about to be written.</param>
        public void OnResultExecuting(ResultExecutingContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.Result is ObjectResult { Value: ResultArgs { StatusCode: JobPortalErrorCodes.TooManyRequests } } answer)
            {
                answer.StatusCode = JobPortalErrorCodes.TooManyRequests;
            }
        }

        /// <summary>
        /// Does nothing after the result was written.
        /// </summary>
        /// <param name="context">The written result.</param>
        public void OnResultExecuted(ResultExecutedContext context)
        {
        }
    }
}
