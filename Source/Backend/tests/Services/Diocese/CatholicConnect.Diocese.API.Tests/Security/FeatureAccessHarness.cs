namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Runs the real FeatureAccessFilter against the attributes of a real controller action, so the access tests of the phase 6 controllers share one harness. The metadata is what the MVC
    /// endpoint would carry: the attributes of the controller class (including the inherited ones) and of the action. The HTTP verb is taken from the action's own attribute.
    /// </summary>
    public static class FeatureAccessHarness
    {
        /// <summary>
        /// Runs the filter for one action and reports whether the action itself would have run.
        /// </summary>
        /// <param name="service">The fake access check the filter asks.</param>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The public action name (own or inherited).</param>
        /// <returns>True when the filter let the action run.</returns>
        public static async Task<bool> RunAsync(IAuthenticationService service, Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(controller);
            var method = controller.GetMethod(action)!;
            object[] actionAttributes = method.GetCustomAttributes(true);
            object[] metadata = [.. controller.GetCustomAttributes(true), .. actionAttributes];
            var http = new DefaultHttpContext();
            http.Request.Method = actionAttributes.Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : actionAttributes.Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : actionAttributes.Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return ran;
        }
    }
}
