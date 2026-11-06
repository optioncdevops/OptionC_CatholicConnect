namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Builds the service provider, the action context and the call to <see cref="FluentValidationFilter"/> shared by the filter tests.
    /// </summary>
    public static class FilterTestHarness
    {
        /// <summary>The trace identifier given to every test HTTP context.</summary>
        public const string TraceId = "trace-123";

        /// <summary>
        /// Builds a provider with the FluentValidation setup and, optionally, the validators of the test DTOs.
        /// </summary>
        /// <param name="registerValidators">True to register <see cref="SampleDtoValidator"/> and <see cref="OtherDtoValidator"/>.</param>
        /// <returns>The service provider.</returns>
        public static ServiceProvider BuildServices(bool registerValidators)
        {
            var services = new ServiceCollection();
            services.AddFluentValidationSetup();

            if (registerValidators)
            {
                services.AddScoped<IValidator<SampleDto>, SampleDtoValidator>();
                services.AddScoped<IValidator<OtherDto>, OtherDtoValidator>();
            }

            return services.BuildServiceProvider();
        }

        /// <summary>
        /// Creates the filter the way the framework does, with the behaviour options of the provider.
        /// </summary>
        /// <param name="services">Provider built by <see cref="BuildServices"/>.</param>
        /// <returns>The filter under test.</returns>
        public static FluentValidationFilter CreateFilter(IServiceProvider services)
        {
            ArgumentNullException.ThrowIfNull(services);
            return new FluentValidationFilter(services.GetRequiredService<IOptions<ApiBehaviorOptions>>());
        }

        /// <summary>
        /// Creates an action context whose request services are the given provider.
        /// </summary>
        /// <param name="services">Provider that resolves the validators.</param>
        /// <param name="arguments">Action arguments by parameter name.</param>
        /// <returns>The executing context.</returns>
        public static ActionExecutingContext CreateContext(IServiceProvider services, Dictionary<string, object?> arguments)
        {
            ArgumentNullException.ThrowIfNull(services);
            var httpContext = new DefaultHttpContext { RequestServices = services, TraceIdentifier = TraceId };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            return new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), arguments, new object());
        }

        /// <summary>
        /// Runs the filter and reports whether it handed control to the action.
        /// </summary>
        /// <param name="filter">Filter under test.</param>
        /// <param name="context">Context built by <see cref="CreateContext"/>.</param>
        /// <returns>True when the action delegate was called.</returns>
        public static async Task<bool> ExecuteAsync(FluentValidationFilter filter, ActionExecutingContext context)
        {
            ArgumentNullException.ThrowIfNull(filter);
            ArgumentNullException.ThrowIfNull(context);

            bool nextCalled = false;
            await filter.OnActionExecutionAsync(context, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(context, new List<IFilterMetadata>(), new object()));
            });

            return nextCalled;
        }
    }
}
