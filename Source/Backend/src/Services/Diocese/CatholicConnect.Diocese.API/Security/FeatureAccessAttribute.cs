namespace CatholicConnect.Diocese.API.Security
{
    /// <summary>
    /// Names the menu feature (Diocese.ModuleFeature) a controller or action belongs to. FeatureAccessFilter checks the signed-in user's
    /// right to it on the server before the action runs: reading needs Read Only or Read/Write, any other verb needs Read/Write.
    /// An action-level attribute wins over the controller-level one. A read action may name a second feature whose read right also lets it run (for example the
    /// Diocese Calendar page reading the events); a change action is always checked on the first feature only.
    /// </summary>
    /// <param name="feature">The feature of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class FeatureAccessAttribute(DioceseFeature feature): Attribute
    {
        /// <summary>
        /// Names the feature of a read action and a second feature whose Read Only or Read/Write right also lets the action run.
        /// </summary>
        /// <param name="feature">The feature of the action.</param>
        /// <param name="alsoReadableBy">The second feature: its read right also allows the action when the method is GET or HEAD.</param>
        public FeatureAccessAttribute(DioceseFeature feature, DioceseFeature alsoReadableBy) : this(feature)
        {
            AlsoReadableBy = alsoReadableBy;
        }

        /// <summary>
        /// Gets the feature whose right is checked.
        /// </summary>
        public DioceseFeature Feature { get; } = feature;

        /// <summary>
        /// Gets the second feature whose read right also allows a GET or HEAD action, or null when only Feature counts.
        /// </summary>
        public DioceseFeature? AlsoReadableBy { get; }
    }

    /// <summary>
    /// The server-side permission check of the Diocese API (decision D9: the legacy rights were only checked in the browser). Registered for
    /// every action; it acts only on actions whose controller or action carries a FeatureAccessAttribute, and answers with the ResultArgs of
    /// IAuthenticationService.CheckFeatureAccessAsync (401, 403 or 500) instead of running the action when the user may not.
    /// </summary>
    public sealed class FeatureAccessFilter(IAuthenticationService service): IAsyncActionFilter
    {
        /// <summary>
        /// Checks the right of the signed-in user to the action's feature, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the menu rights on the server, read fresh from the database on every request.
        /// Request Flow: MVC pipeline -> FeatureAccessFilter.OnActionExecutionAsync() -> IAuthenticationService.CheckFeatureAccessAsync() -> action.
        /// Business Logic: GET and HEAD need Read Only or Read/Write; POST, PUT and DELETE need Read/Write. When the right on the feature is refused (Forbidden) for a GET or
        /// HEAD action that names a second feature (AlsoReadableBy), a read right on that feature lets the action run; a change action, a sign-in failure (401) or an error
        /// (500) never falls back.
        /// Response Details: The action's own answer, or the ResultArgs of the refusal with its status code.
        /// </remarks>
        /// <param name="context">The action about to run.</param>
        /// <param name="next">Runs the action.</param>
        /// <returns>A task that completes when the action has run or has been refused.</returns>
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            var access = context.ActionDescriptor.EndpointMetadata.OfType<FeatureAccessAttribute>().LastOrDefault();
            if (access is null)
            {
                await next();
                return;
            }

            string method = context.HttpContext.Request.Method;
            bool requiresWrite = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method);
            var result = await service.CheckFeatureAccessAsync(access.Feature, requiresWrite);
            if (result.StatusCode == ErrorCodes.Forbidden && !requiresWrite && access.AlsoReadableBy is { } alsoReadableBy)
            {
                result = await service.CheckFeatureAccessAsync(alsoReadableBy, false);
            }

            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
