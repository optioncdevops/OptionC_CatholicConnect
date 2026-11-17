namespace CatholicConnect.Donor.API.Security
{
    /// <summary>
    /// Names the roles that may run a controller or action of the Donor API (the menu is per role, so access is per role).
    /// DonorRoleAccessFilter checks on the server, before the action runs, that the signed-in user works in one of these roles and that the
    /// database still confirms it. An action-level attribute wins over the controller-level one.
    /// </summary>
    /// <param name="roles">The roles that may run the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class DonorRoleAccessAttribute(params DonorRole[] roles): Attribute
    {
        /// <summary>
        /// Gets the roles that may run the controller or action.
        /// </summary>
        public IReadOnlyCollection<DonorRole> Roles { get; } = roles;
    }

    /// <summary>
    /// The server-side role check of the Donor API (the legacy DMS_* APIs had no role or ownership check). Registered for every action; it acts
    /// only on actions whose controller or action carries a DonorRoleAccessAttribute, and answers with the ResultArgs of
    /// IAuthenticationService.CheckRoleAccessAsync (401, 403 or 500) instead of running the action when the user may not.
    /// </summary>
    public sealed class DonorRoleAccessFilter(IAuthenticationService service): IAsyncActionFilter
    {
        /// <summary>
        /// Checks the role of the signed-in user against the action's roles, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the role menu on the server, read fresh from the database on every request (Donor.usp_Authentication_GetAccess).
        /// Request Flow: MVC pipeline -> DonorRoleAccessFilter.OnActionExecutionAsync() -> IAuthenticationService.CheckRoleAccessAsync() -> action.
        /// Business Logic: Every verb is checked the same way: the menu has no read-only right.
        /// Response Details: The action's own answer, or the ResultArgs of the refusal with its status code.
        /// </remarks>
        /// <param name="context">The action about to run.</param>
        /// <param name="next">Runs the action.</param>
        /// <returns>A task that completes when the action has run or has been refused.</returns>
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            var access = context.ActionDescriptor.EndpointMetadata.OfType<DonorRoleAccessAttribute>().LastOrDefault();
            if (access is null)
            {
                await next();
                return;
            }

            var result = await service.CheckRoleAccessAsync(access.Roles);
            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
