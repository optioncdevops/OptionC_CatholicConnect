namespace CatholicConnect.AIAssistant.API.Security
{
    /// <summary>
    /// Names the AI Integration menu page (ParishAcutis.ModuleFeature) a controller or action belongs to. StaffAccessFilter checks, on the server, that the token is an
    /// Acutis staff token and that the signed-in user has the right to the page: reading needs Read Only or Read/Write, any other verb needs Read/Write.
    /// An action-level attribute wins over the controller-level one.
    /// </summary>
    /// <param name="feature">The page of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class StaffAccessAttribute(AIAssistantFeature feature): Attribute
    {
        /// <summary>
        /// Gets the page whose right is checked.
        /// </summary>
        public AIAssistantFeature Feature { get; } = feature;
    }

    /// <summary>
    /// Registers the server-side right check of the staff pages in the MVC filter pipeline.
    /// </summary>
    public static class StaffAccessFilterExtension
    {
        /// <summary>
        /// Registers StaffAccessFilter as a global authorization filter, which MVC runs before model binding, the automatic 400 for an invalid model and FluentValidationFilter (authorization before validation).
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddStaffAccessFilter(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddScoped<StaffAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<StaffAccessFilter>(StaffAccessFilter.FilterOrder));
            return services;
        }
    }

    /// <summary>
    /// The server-side right check of the AI Integration staff pages, an authorization filter: MVC runs it before model binding and before the automatic 400 of an
    /// invalid model, so a caller without the right never learns the validation rules. Registered for every action; it acts only on actions whose controller or
    /// action carries a StaffAccessAttribute. A token of the Diocese or Parish portal is refused even when its user id equals an Acutis staff id, because the staff
    /// rights are keyed by the Acutis user id; then IStaffAccessService.CheckStaffAccessAsync reads the right fresh from the database.
    /// </summary>
    public sealed class StaffAccessFilter(IStaffAccessService service, UserContextData userContext, ILogger<StaffAccessFilter> logger): IAsyncAuthorizationFilter
    {
        /// <summary>
        /// The order of the filter among the authorization filters: it runs first, before any other filter of the pipeline.
        /// </summary>
        public const int FilterOrder = -1;

        /// <summary>
        /// Checks the token and the right of the signed-in staff user to the action's page, and sets the refusal as the result when either is missing.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the Acutis menu rights on the server for the AI Integration pages, read fresh from the database on every request.
        /// Request Flow: MVC pipeline -> StaffAccessFilter.OnAuthorizationAsync() -> IStaffAccessService.CheckStaffAccessAsync().
        /// Validation Details: The token must carry an audience ending with ".ParishAcutis"; GET and HEAD need Read Only or Read/Write, POST, PUT and DELETE need Read/Write.
        /// Business Logic: A portal token answers 403 with the staff-only message and is logged.
        /// Response Details: No result when the caller may continue; otherwise the ResultArgs of the refusal with its status code, and the action does not run.
        /// </remarks>
        /// <param name="context">The action about to be authorized.</param>
        /// <returns>A task that completes when the check is done.</returns>
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            var access = context.ActionDescriptor.EndpointMetadata.OfType<StaffAccessAttribute>().LastOrDefault();
            if (access is null)
            {
                return;
            }

            bool isStaffToken = context.HttpContext.User.Claims.Any(claim => claim.Type == JwtRegisteredClaimNames.Aud && claim.Value.EndsWith(AIAssistantAudience.StaffSuffix, StringComparison.Ordinal));
            if (!isStaffToken)
            {
                AppLogger.LogWarning(logger, null, AIAssistantLogMessages.NotStaffToken, userContext.UserId);
                context.Result = new ObjectResult(new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = AIAssistantMessages.StaffOnly }) { StatusCode = ErrorCodes.Forbidden };
                return;
            }

            string method = context.HttpContext.Request.Method;
            bool requiresWrite = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method);
            var result = await service.CheckStaffAccessAsync(access.Feature, requiresWrite);
            if (result.StatusCode != ErrorCodes.Success)
            {
                context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
            }
        }
    }
}
