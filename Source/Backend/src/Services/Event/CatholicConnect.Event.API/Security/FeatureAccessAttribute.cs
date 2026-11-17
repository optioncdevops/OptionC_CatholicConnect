namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// Names the menu feature (Event.ModuleFeature) a controller or action belongs to. FeatureAccessFilter checks the signed-in user's
    /// right to it on the server before the action runs: reading needs Read Only or Read/Write, any other verb needs Read/Write.
    /// An action-level attribute wins over the controller-level one.
    /// </summary>
    /// <param name="feature">The feature of the controller or action.</param>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class FeatureAccessAttribute(EventFeature feature): Attribute
    {
        /// <summary>
        /// Gets the feature whose right is checked.
        /// </summary>
        public EventFeature Feature { get; } = feature;
    }

    /// <summary>
    /// Marks an action whose menu feature (right) is the one of the support data node the request names (SupportDataNodeFeature), for the actions that
    /// serve eight lists. FeatureAccessFilter reads the node from the action's argument (ISupportDataNode) and checks the right on that node's feature:
    /// reading needs Read Only or Read/Write, any other verb needs Read/Write. An action whose node cannot be mapped is refused (403).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class NodeFeatureAccessAttribute: Attribute
    {
    }

    /// <summary>
    /// The server-side permission check of the Event API. Registered for every action; it acts only on actions whose controller or action
    /// carries a FeatureAccessAttribute or a NodeFeatureAccessAttribute, and answers with the ResultArgs of IAuthenticationService.CheckFeatureAccessAsync
    /// (401, 403 or 500) instead of running the action when the user may not.
    /// </summary>
    public sealed class FeatureAccessFilter(IAuthenticationService service): IAsyncActionFilter
    {
        /// <summary>
        /// The order the filter is registered with. It is below the default order (0) of the FluentValidation filter, so the right is checked before the body is
        /// validated: a user without the right gets 403 for any body, never the 400 validation answer.
        /// </summary>
        public const int FilterOrder = -1000;

        /// <summary>
        /// Checks the right of the signed-in user to the action's feature, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the menu rights on the server, read fresh from the database on every request.
        /// Request Flow: MVC pipeline -> FeatureAccessFilter.OnActionExecutionAsync() -> IAuthenticationService.CheckFeatureAccessAsync() -> action.
        /// Business Logic: GET and HEAD need Read Only or Read/Write; POST, PUT and DELETE need Read/Write. An action marked NodeFeatureAccess is checked
        /// against the feature of the support data node of its request; a node that maps to no feature is refused with Forbidden.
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
            bool byNode = context.ActionDescriptor.EndpointMetadata.OfType<NodeFeatureAccessAttribute>().Any();
            if (access is null && !byNode)
            {
                await next();
                return;
            }

            var feature = access?.Feature;
            if (feature is null)
            {
                var node = context.ActionArguments.Values.OfType<ISupportDataNode>().FirstOrDefault();
                feature = node is not null && SupportDataNodeFeature.Map.TryGetValue(node.NodeId, out var mapped) ? mapped : null;
            }

            string method = context.HttpContext.Request.Method;
            bool requiresWrite = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method);
            var result = feature is null ? new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden } : await service.CheckFeatureAccessAsync(feature.Value, requiresWrite);
            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
