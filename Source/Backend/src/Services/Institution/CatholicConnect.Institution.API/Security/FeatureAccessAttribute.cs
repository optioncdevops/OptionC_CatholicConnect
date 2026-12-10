namespace CatholicConnect.Institution.API.Security
{
    /// <summary>
    /// Names the menu feature (Institution.ModuleFeature) a controller or action belongs to. FeatureAccessFilter checks the signed-in account on the server before the action runs:
    /// the account in the institution of its token, fresh from the database, then its effective right to the feature (reading needs Read Only or Read/Write, any other verb needs
    /// Read/Write). An action-level attribute wins over the controller-level one. Every feature of IN3 / IN5 carries one.
    /// </summary>
    /// <param name="feature">The feature of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class FeatureAccessAttribute(InstitutionFeature feature): Attribute
    {
        /// <summary>
        /// Gets the feature whose right is checked.
        /// </summary>
        public InstitutionFeature Feature { get; } = feature;

        /// <summary>
        /// Gets or sets a value indicating whether the action needs Read/Write whatever its verb (a GET that reads data only a writer may see, such as the person search of
        /// Add Staff over the whole diocese).
        /// </summary>
        public bool RequiresWrite { get; set; }
    }

    /// <summary>
    /// The server-side permission check of the Institution API (the Congregation, Diocese and Parish pattern). Registered for every action; it acts only on actions whose controller
    /// or action carries a FeatureAccessAttribute, and answers with the ResultArgs of IAuthenticationService.CheckFeatureAccessAsync (401, 403 or 500) instead of running the action
    /// when the account may not.
    /// </summary>
    public sealed class FeatureAccessFilter(IAuthenticationService service): IAsyncActionFilter
    {
        /// <summary>
        /// The order the filter is registered with: below the FluentValidation filter (0), so a refused caller gets 401 / 403 for any body, never the 400 validation answer.
        /// </summary>
        public const int FilterOrder = -1000;

        /// <summary>
        /// Checks the account and its right to the action's feature, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the menu rights on the server, read fresh from the database on every request.
        /// Request Flow: MVC pipeline -> FeatureAccessFilter.OnActionExecutionAsync() -> IAuthenticationService.CheckFeatureAccessAsync() -> action.
        /// Business Logic: GET and HEAD need Read Only or Read/Write (Read/Write when the attribute sets RequiresWrite); POST, PUT and DELETE need Read/Write.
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
            var request = new FeatureAccessRequest { Feature = access.Feature, RequiresWrite = access.RequiresWrite || (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method)) };
            var result = await service.CheckFeatureAccessAsync(request);
            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
