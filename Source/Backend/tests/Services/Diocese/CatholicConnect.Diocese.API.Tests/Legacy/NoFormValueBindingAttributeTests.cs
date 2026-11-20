namespace CatholicConnect.Diocese.API.Tests.Legacy
{
    /// <summary>
    /// Tests for <see cref="NoFormValueBindingAttribute"/>: the form value providers are removed before model binding (so a multipart body
    /// is left for the forwarder) and the route value provider stays; the legacy controller carries the attribute.
    /// </summary>
    public class NoFormValueBindingAttributeTests
    {
        [Fact]
        public void OnResourceExecuting_RemovesTheFormValueProvidersAndKeepsTheRouteOne()
        {
            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
            IList<IValueProviderFactory> factories = [new FormValueProviderFactory(), new FormFileValueProviderFactory(), new JQueryFormValueProviderFactory(), new RouteValueProviderFactory(), new QueryStringValueProviderFactory()];
            var context = new ResourceExecutingContext(actionContext, [], factories);

            new NoFormValueBindingAttribute().OnResourceExecuting(context);

            Assert.Equal([typeof(RouteValueProviderFactory), typeof(QueryStringValueProviderFactory)], context.ValueProviderFactories.Select(factory => factory.GetType()));
        }

        [Fact]
        public void LegacyDioceseController_CarriesTheAttribute()
        {
            Assert.NotNull(typeof(LegacyDioceseController).GetCustomAttribute<NoFormValueBindingAttribute>());
        }
    }
}
