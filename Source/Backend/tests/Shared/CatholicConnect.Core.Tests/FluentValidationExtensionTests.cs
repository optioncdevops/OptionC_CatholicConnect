namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="FluentValidationExtension"/>: the filter is registered for every controller and invalid model state answers 400.
    /// </summary>
    public sealed class FluentValidationExtensionTests
    {
        [Fact]
        public void AddFluentValidationSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => FluentValidationExtension.AddFluentValidationSetup(null!));
        }

        [Fact]
        public void AddFluentValidationSetup_Services_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            var returned = services.AddFluentValidationSetup();

            Assert.Same(services, returned);
        }

        [Fact]
        public void AddFluentValidationSetup_Services_RegistersTheFilterInMvcOptions()
        {
            using var provider = FilterTestHarness.BuildServices(registerValidators: false);

            var options = provider.GetRequiredService<IOptions<MvcOptions>>().Value;

            Assert.Contains(options.Filters, filter => filter is TypeFilterAttribute attribute && attribute.ImplementationType == typeof(FluentValidationFilter));
        }

        [Fact]
        public void AddFluentValidationSetup_Services_ConfiguresTheInvalidModelStateResponseFactory()
        {
            using var provider = FilterTestHarness.BuildServices(registerValidators: false);

            var options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;

            Assert.NotNull(options.InvalidModelStateResponseFactory);
        }

        [Fact]
        public void InvalidModelStateResponseFactory_FieldErrors_ReturnsBadRequestWithTheFieldErrorsAndTraceId()
        {
            using var provider = FilterTestHarness.BuildServices(registerValidators: false);
            var options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;
            var modelState = new ModelStateDictionary();
            modelState.AddModelError("Name", "Name is required.");
            modelState.AddModelError("Age", "Age is invalid.");
            var httpContext = new DefaultHttpContext { TraceIdentifier = "trace-9" };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor(), modelState);

            var action = options.InvalidModelStateResponseFactory(actionContext);

            var badRequest = Assert.IsType<BadRequestObjectResult>(action);
            var body = Assert.IsType<ResultArgs>(badRequest.Value);
            Assert.Equal(ErrorCodes.BadRequest, body.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, body.StatusMessage);
            Assert.Equal("trace-9", body.TraceId);
            Assert.Equal(2, body.Errors.Count);
            Assert.Contains(body.Errors, error => error.Field == "Name" && error.Message == "Name is required.");
            Assert.Contains(body.Errors, error => error.Field == "Age" && error.Message == "Age is invalid.");
        }

        [Fact]
        public void InvalidModelStateResponseFactory_BlankKeyAndMessage_UsesTheFallbackFieldAndMessage()
        {
            using var provider = FilterTestHarness.BuildServices(registerValidators: false);
            var options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;
            var modelState = new ModelStateDictionary();
            modelState.AddModelError(string.Empty, string.Empty);
            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor(), modelState);

            var action = options.InvalidModelStateResponseFactory(actionContext);

            var body = Assert.IsType<ResultArgs>(Assert.IsType<BadRequestObjectResult>(action).Value);
            var error = Assert.Single(body.Errors);
            Assert.Equal("request", error.Field);
            Assert.Equal("Invalid value.", error.Message);
        }

        [Fact]
        public void InvalidModelStateResponseFactory_EntryWithoutErrors_IsIgnored()
        {
            using var provider = FilterTestHarness.BuildServices(registerValidators: false);
            var options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;
            var modelState = new ModelStateDictionary();
            modelState.SetModelValue("Name", "Lombardy", "Lombardy");
            modelState.AddModelError("Age", "Age is invalid.");
            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor(), modelState);

            var action = options.InvalidModelStateResponseFactory(actionContext);

            var body = Assert.IsType<ResultArgs>(Assert.IsType<BadRequestObjectResult>(action).Value);
            var error = Assert.Single(body.Errors);
            Assert.Equal("Age", error.Field);
        }
    }
}
