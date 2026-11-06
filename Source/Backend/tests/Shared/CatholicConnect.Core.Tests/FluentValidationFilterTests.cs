namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="FluentValidationFilter"/>: validators run before the action and failures answer 400 with the field errors.
    /// </summary>
    public sealed class FluentValidationFilterTests
    {
        [Fact]
        public async Task OnActionExecutionAsync_ValidDto_CallsNextAndLeavesTheResultUnset()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, new Dictionary<string, object?> { ["input"] = new SampleDto { Name = "Lombardy", Age = 3 } });

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.True(nextCalled);
            Assert.Null(context.Result);
            Assert.True(context.ModelState.IsValid);
        }

        [Fact]
        public async Task OnActionExecutionAsync_InvalidDto_ShortCircuitsWithBadRequestAndFieldErrors()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, new Dictionary<string, object?> { ["input"] = new SampleDto { Name = string.Empty, Age = 0 } });

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.False(nextCalled);
            var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
            var body = Assert.IsType<ResultArgs>(badRequest.Value);
            Assert.Equal(ErrorCodes.BadRequest, body.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, body.StatusMessage);
            Assert.Equal(FilterTestHarness.TraceId, body.TraceId);
            Assert.Equal(2, body.Errors.Count);
            Assert.Contains(body.Errors, error => error.Field == nameof(SampleDto.Name) && error.Message == SampleDtoValidator.NameRequired);
            Assert.Contains(body.Errors, error => error.Field == nameof(SampleDto.Age) && error.Message == SampleDtoValidator.AgeInvalid);
        }

        [Fact]
        public async Task OnActionExecutionAsync_InvalidDto_AddsTheFailuresToTheModelState()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, new Dictionary<string, object?> { ["input"] = new SampleDto { Name = string.Empty, Age = 5 } });

            await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.False(context.ModelState.IsValid);
            Assert.Equal(SampleDtoValidator.NameRequired, context.ModelState[nameof(SampleDto.Name)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task OnActionExecutionAsync_SeveralInvalidArguments_ReportsTheErrorsOfEveryArgument()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var arguments = new Dictionary<string, object?>
            {
                ["input"] = new SampleDto { Name = string.Empty, Age = 4 },
                ["other"] = new OtherDto { Code = string.Empty }
            };
            var context = FilterTestHarness.CreateContext(services, arguments);

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.False(nextCalled);
            var body = Assert.IsType<ResultArgs>(Assert.IsType<BadRequestObjectResult>(context.Result).Value);
            Assert.Equal(2, body.Errors.Count);
            Assert.Contains(body.Errors, error => error.Field == nameof(SampleDto.Name));
            Assert.Contains(body.Errors, error => error.Field == nameof(OtherDto.Code) && error.Message == OtherDtoValidator.CodeRequired);
        }

        [Fact]
        public async Task OnActionExecutionAsync_FirstArgumentValidSecondInvalid_ReportsOnlyTheSecond()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var arguments = new Dictionary<string, object?>
            {
                ["input"] = new SampleDto { Name = "Lombardy", Age = 4 },
                ["other"] = new OtherDto { Code = string.Empty }
            };
            var context = FilterTestHarness.CreateContext(services, arguments);

            await FilterTestHarness.ExecuteAsync(filter, context);

            var body = Assert.IsType<ResultArgs>(Assert.IsType<BadRequestObjectResult>(context.Result).Value);
            var error = Assert.Single(body.Errors);
            Assert.Equal(nameof(OtherDto.Code), error.Field);
        }

        [Fact]
        public async Task OnActionExecutionAsync_NoValidatorRegistered_CallsNext()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: false);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, new Dictionary<string, object?> { ["input"] = new SampleDto() });

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.True(nextCalled);
            Assert.Null(context.Result);
        }

        [Fact]
        public async Task OnActionExecutionAsync_ArgumentTypeWithoutValidator_CallsNext()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var arguments = new Dictionary<string, object?>
            {
                ["id"] = 5,
                ["text"] = "free text",
                ["free"] = new UnvalidatedDto()
            };
            var context = FilterTestHarness.CreateContext(services, arguments);

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.True(nextCalled);
            Assert.Null(context.Result);
        }

        [Fact]
        public async Task OnActionExecutionAsync_NullArgument_CallsNext()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, new Dictionary<string, object?> { ["input"] = null });

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.True(nextCalled);
            Assert.Null(context.Result);
        }

        [Fact]
        public async Task OnActionExecutionAsync_NoArguments_CallsNext()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, []);

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.True(nextCalled);
        }

        [Fact]
        public async Task OnActionExecutionAsync_BindingErrorAlreadyInModelState_AnswersThroughTheSameFactory()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, new Dictionary<string, object?> { ["input"] = new SampleDto { Name = "Lombardy", Age = 2 } });
            context.ModelState.AddModelError("body", "The JSON value could not be converted.");

            bool nextCalled = await FilterTestHarness.ExecuteAsync(filter, context);

            Assert.False(nextCalled);
            var body = Assert.IsType<ResultArgs>(Assert.IsType<BadRequestObjectResult>(context.Result).Value);
            var error = Assert.Single(body.Errors);
            Assert.Equal("body", error.Field);
            Assert.Equal("The JSON value could not be converted.", error.Message);
        }

        [Fact]
        public async Task OnActionExecutionAsync_NullContext_ThrowsArgumentNullException()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);

            await Assert.ThrowsAsync<ArgumentNullException>(() => filter.OnActionExecutionAsync(null!, () => Task.FromResult<ActionExecutedContext>(null!)));
        }

        [Fact]
        public async Task OnActionExecutionAsync_NullNext_ThrowsArgumentNullException()
        {
            using var services = FilterTestHarness.BuildServices(registerValidators: true);
            var filter = FilterTestHarness.CreateFilter(services);
            var context = FilterTestHarness.CreateContext(services, []);

            await Assert.ThrowsAsync<ArgumentNullException>(() => filter.OnActionExecutionAsync(context, null!));
        }
    }
}
