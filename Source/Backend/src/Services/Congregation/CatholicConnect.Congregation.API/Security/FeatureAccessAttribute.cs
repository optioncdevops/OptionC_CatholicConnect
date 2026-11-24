namespace CatholicConnect.Congregation.API.Security
{
    /// <summary>
    /// Names the menu feature (Congregation.ModuleFeature) a controller or action belongs to. FeatureAccessFilter checks the signed-in account on the server before the
    /// action runs: the account fresh from the database, then its role's right to the feature (reading needs Read Only or Read/Write, any other verb needs Read/Write).
    /// An action-level attribute wins over the controller-level one. ProvincialOnly keeps the role rule of RC15 (adding, transferring and assigning members, the works,
    /// the parish proposals and the users are the Provincial's) on top of the rights.
    /// </summary>
    /// <param name="feature">The feature of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class FeatureAccessAttribute(CongregationFeature feature): Attribute
    {
        /// <summary>
        /// Gets the feature whose right is checked.
        /// </summary>
        public CongregationFeature Feature { get; } = feature;

        /// <summary>
        /// Gets or sets a value indicating whether only a Provincial may run the action (a Local Superior gets Forbidden whatever the right).
        /// </summary>
        public bool ProvincialOnly { get; set; }
    }

    /// <summary>
    /// The server-side permission check of the Congregation API (the Diocese and Parish pattern). Registered for every action; it acts only on actions whose controller or
    /// action carries a FeatureAccessAttribute, and answers with the ResultArgs of IAuthenticationService.CheckFeatureAccessAsync (401, 403 or 500) instead of running the
    /// action when the account may not.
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
        /// Purpose: Enforce the menu rights and the portal roles on the server, read fresh from the database on every request.
        /// Request Flow: MVC pipeline -> FeatureAccessFilter.OnActionExecutionAsync() -> IAuthenticationService.CheckFeatureAccessAsync() -> action.
        /// Business Logic: GET and HEAD need Read Only or Read/Write; POST, PUT and DELETE need Read/Write; a ProvincialOnly action also needs a Provincial.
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
            var request = new FeatureAccessRequest { Feature = access.Feature, RequiresWrite = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method), ProvincialOnly = access.ProvincialOnly };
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
