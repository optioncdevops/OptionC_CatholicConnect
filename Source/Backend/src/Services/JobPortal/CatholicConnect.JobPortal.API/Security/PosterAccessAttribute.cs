namespace CatholicConnect.JobPortal.API.Security
{
    /// <summary>
    /// Marks a controller or action that only a current Poster of a diocese, parish or organization may run (phase JP1a: the job and employer actions).
    /// PosterAccessFilter checks it on the server, before the action runs, against the account as the database holds it now.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class PosterAccessAttribute: Attribute
    {
    }

    /// <summary>
    /// The server-side poster check of the Job Portal API. Registered for every action; it acts only on actions whose controller or action carries a
    /// PosterAccessAttribute, and answers with the ResultArgs of IAuthenticationService.CheckPosterAccessAsync (401, 403 or 500) instead of running the action when
    /// the account may not, so a Job Seeker token never reaches a poster action.
    /// </summary>
    public sealed class PosterAccessFilter(IAuthenticationService service): IAsyncActionFilter
    {
        /// <summary>
        /// Checks that the signed-in account is a current Poster, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the poster role on the server, read fresh from the database on every request (the role in the token is not trusted).
        /// Request Flow: MVC pipeline -> PosterAccessFilter.OnActionExecutionAsync() -> IAuthenticationService.CheckPosterAccessAsync() -> action.
        /// Business Logic: Every verb is checked the same way. The procedures check the unit of each job again, so the filter is the first of two locks.
        /// Response Details: The action's own answer, or the ResultArgs of the refusal with its status code.
        /// </remarks>
        /// <param name="context">The action about to run.</param>
        /// <param name="next">Runs the action.</param>
        /// <returns>A task that completes when the action has run or has been refused.</returns>
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            if (!context.ActionDescriptor.EndpointMetadata.OfType<PosterAccessAttribute>().Any())
            {
                await next();
                return;
            }

            var result = await service.CheckPosterAccessAsync();
            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
