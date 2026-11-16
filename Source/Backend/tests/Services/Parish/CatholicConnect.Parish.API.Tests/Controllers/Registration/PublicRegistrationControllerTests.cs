namespace CatholicConnect.Parish.API.Tests.Controllers.Registration
{
    /// <summary>
    /// Tests for <see cref="PublicRegistrationController"/>: the class is anonymous, rate limited by the public policy and carries no feature; the key travels in the
    /// query string and the forms as JSON; each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class PublicRegistrationControllerTests
    {
        private readonly FakePublicRegistrationService _service = new();

        private PublicRegistrationController Controller()
        {
            return new PublicRegistrationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_IsAnonymousRateLimitedAndWithoutFeature()
        {
            Assert.NotNull(typeof(PublicRegistrationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(PublicRegistrationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(PublicRegistrationController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(PublicRateLimit.PolicyName, typeof(PublicRegistrationController).GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName);
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PublicRegistrationController), nameof(PublicRegistrationController.GetRegistrationForm)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PublicRegistrationController), nameof(PublicRegistrationController.RegisterFamily)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PublicRegistrationController), nameof(PublicRegistrationController.RegisterMember)));
            Assert.NotNull(typeof(PublicRegistrationController).GetMethod(nameof(PublicRegistrationController.GetRegistrationForm))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(PublicRegistrationController).GetMethod(nameof(PublicRegistrationController.RegisterFamily))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(PublicRegistrationController).GetMethod(nameof(PublicRegistrationController.RegisterMember))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetRegistrationForm_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = Guid.NewGuid();

            var result = await Controller().GetRegistrationForm(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicRegistrationService.GetFormAsync)], _service.Calls);
            Assert.Equal(key, _service.LastArgument);
        }

        [Fact]
        public async Task GetRegistrationForm_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.RegistrationLinkInvalid };

            var result = await Controller().GetRegistrationForm(Guid.Empty);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RegisterFamily_ServiceAnswersCreated_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.RegistrationSubmitted };
            var input = new PublicFamilyRegistrationDTO { Key = Guid.NewGuid(), Name = "Newcomers" };

            var result = await Controller().RegisterFamily(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicRegistrationService.SubmitFamilyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RegisterMember_ServiceAnswersConflict_Returns409AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.RegistrationClosed };
            var input = new PublicMemberRegistrationDTO { Key = Guid.NewGuid(), FirstName = "John" };

            var result = await Controller().RegisterMember(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicRegistrationService.SubmitMemberAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
