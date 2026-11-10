namespace CatholicConnect.ParishAcutis.API.Security
{
    /// <summary>
    /// Names the menu feature (ParishAcutis.ModuleFeature) a controller or action belongs to. FeatureAccessFilter checks the signed-in user's
    /// right to it on the server before the action runs: reading needs Read Only or Read/Write, any other verb needs Read/Write.
    /// An action-level attribute wins over the controller-level one.
    /// </summary>
    /// <param name="feature">The feature of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class FeatureAccessAttribute(ParishAcutisFeature feature): Attribute
    {
        /// <summary>
        /// Gets the feature whose right is checked.
        /// </summary>
        public ParishAcutisFeature Feature { get; } = feature;
    }

    /// <summary>
    /// The server-side permission check of the ParishAcutis API (decision D9: the legacy rights were only checked in the browser). Registered for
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
        /// Business Logic: GET and HEAD need Read Only or Read/Write; POST, PUT and DELETE need Read/Write.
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
            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
