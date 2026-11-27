namespace CatholicConnect.Parish.API.Security
{
    /// <summary>
    /// Names the menu feature (Parish.ModuleFeature) a controller or action belongs to. FeatureAccessFilter checks the signed-in user's
    /// right to it on the server before the action runs: reading needs Read Only or Read/Write, any other verb needs Read/Write.
    /// An action-level attribute wins over the controller-level one. ReadIsEnough lets a non-reading action run with Read Only (a parishioner's request about
    /// an entry of the own register, phase 6), the procedure then limiting what the caller may touch.
    /// </summary>
    /// <param name="feature">The feature of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class FeatureAccessAttribute(ParishFeature feature): Attribute
    {
        /// <summary>
        /// Gets the feature whose right is checked.
        /// </summary>
        public ParishFeature Feature { get; } = feature;

        /// <summary>
        /// Gets or sets a value indicating whether Read Only is enough for the action whatever its verb (false: only GET and HEAD may run with Read Only).
        /// </summary>
        public bool ReadIsEnough { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the action needs Read/Write whatever its verb (false: a GET or HEAD runs with Read Only). A staff-only read, such as the
        /// Virtual Store item list with the notes for the office, sets it, so a Read Only role cannot call it.
        /// </summary>
        public bool WriteRequired { get; set; }
    }

    /// <summary>
    /// The server-side permission check of the Parish API (decision P6: the legacy rights were only checked in the browser). Registered for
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
        /// Business Logic: GET and HEAD need Read Only or Read/Write; POST, PUT and DELETE need Read/Write unless the attribute says ReadIsEnough; an action whose attribute
        /// says WriteRequired needs Read/Write whatever its verb.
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
            bool requiresWrite = access.WriteRequired || (!access.ReadIsEnough && !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method));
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
