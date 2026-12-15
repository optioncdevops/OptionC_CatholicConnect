namespace CatholicConnect.Parish.API.Tests.Controllers.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationController"/>: the class is protected by the token and the New Registrations feature (3), no action overrides it or is
    /// anonymous, the reads take the query string and the decisions JSON, each action calls its service method once with the request value and maps the status of the
    /// ResultArgs to the HTTP answer.
    /// </summary>
    public class RegistrationControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(RegistrationController.GetRegistrations),
            nameof(RegistrationController.GetRegistration),
            nameof(RegistrationController.GetRegistrationLink),
            nameof(RegistrationController.SearchRegistrationFamilies),
            nameof(RegistrationController.ApproveRegistration),
            nameof(RegistrationController.RejectRegistration),
            nameof(RegistrationController.SetRegistrationLink)
        ];

        private readonly FakeRegistrationService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        private RegistrationController Controller()
        {
            return new RegistrationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheNewRegistrationsFeature()
        {
            Assert.NotNull(typeof(RegistrationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(RegistrationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.NewRegistrations, typeof(RegistrationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(RegistrationController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(RegistrationController), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RegistrationController), nameof(RegistrationController.GetRegistrations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RegistrationController), nameof(RegistrationController.GetRegistration)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RegistrationController), nameof(RegistrationController.GetRegistrationLink)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RegistrationController), nameof(RegistrationController.SearchRegistrationFamilies)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RegistrationController), nameof(RegistrationController.ApproveRegistration)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RegistrationController), nameof(RegistrationController.RejectRegistration)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RegistrationController), nameof(RegistrationController.SetRegistrationLink)));
        }

        [Theory]
        [InlineData(nameof(RegistrationController.ApproveRegistration))]
        [InlineData(nameof(RegistrationController.RejectRegistration))]
        [InlineData(nameof(RegistrationController.SetRegistrationLink))]
        public void Decisions_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(RegistrationController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetRegistrations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new RegistrationQueryDTO { Kind = 1, Status = 1 };

            var result = await Controller().GetRegistrations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.GetRegistrationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRegistration_ServiceAnswersNotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRegistration(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetRegistrationLink_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetRegistrationLink();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.GetLinkAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchRegistrationFamilies_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new RegistrationFamilyQueryDTO { Search = "Pl" };

            var result = await Controller().SearchRegistrationFamilies(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task ApproveRegistration_ServiceAnswersConflict_Returns409AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.RegistrationDecided };
            var input = new RegistrationApproveDTO { Id = 4, FamilyId = 2 };

            var result = await Controller().ApproveRegistration(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.ApproveAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RejectRegistration_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new RegistrationRejectDTO { Id = 4, Reason = "Not of this parish." };

            var result = await Controller().RejectRegistration(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.RejectAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetRegistrationLink_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new RegistrationLinkDTO { IsOpen = true };

            var result = await Controller().SetRegistrationLink(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.SetLinkAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetRegistrationLink_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().SetRegistrationLink(new RegistrationLinkDTO { IsOpen = false });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
