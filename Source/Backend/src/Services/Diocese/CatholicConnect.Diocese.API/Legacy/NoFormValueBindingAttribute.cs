namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Keeps MVC from reading a form body before the action runs, so a multipart upload or a form post can be streamed on unchanged by
    /// LegacyDioceseForwarder. MVC's form value providers would otherwise read (and use up) the request body during model binding.
    /// The route values are still bound.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class NoFormValueBindingAttribute: Attribute, IResourceFilter
    {
        /// <summary>
        /// Removes the form and form-file value providers before model binding.
        /// </summary>
        /// <param name="context">The resource about to run.</param>
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            context.ValueProviderFactories.RemoveType<FormValueProviderFactory>();
            context.ValueProviderFactories.RemoveType<FormFileValueProviderFactory>();
            context.ValueProviderFactories.RemoveType<JQueryFormValueProviderFactory>();
        }

        /// <summary>
        /// Nothing to do after the resource ran.
        /// </summary>
        /// <param name="context">The resource that ran.</param>
        public void OnResourceExecuted(ResourceExecutedContext context)
        {
        }
    }
}
