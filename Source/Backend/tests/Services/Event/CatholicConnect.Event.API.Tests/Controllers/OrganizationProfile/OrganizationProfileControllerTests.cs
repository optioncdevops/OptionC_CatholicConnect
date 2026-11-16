namespace CatholicConnect.Event.API.Tests.Controllers.OrganizationProfile
{
    /// <summary>
    /// Tests for <see cref="OrganizationProfileController"/>: the class needs a token and the Organization Profile right, each action has its verb, calls its
    /// service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class OrganizationProfileControllerTests
    {
        private readonly FakeOrganizationProfileService _service = new();

        private OrganizationProfileController Controller()
        {
            return new OrganizationProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheOrganizationProfileRight()
        {
            Assert.NotNull(typeof(OrganizationProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(OrganizationProfileController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.OrganizationProfile, typeof(OrganizationProfileController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(OrganizationProfileController), nameof(OrganizationProfileController.GetOrganizationProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(OrganizationProfileController), nameof(OrganizationProfileController.GetOrganizationProfileOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(OrganizationProfileController), nameof(OrganizationProfileController.SaveOrganizationProfile)));
        }

        [Fact]
        public void Dto_DoesNotAcceptAParishFromTheRequest()
        {
            string[] names = [.. typeof(OrganizationProfileDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("OrganizationId", names);
        }

        [Fact]
        public async Task GetOrganizationProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetOrganizationProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationProfileService.GetOrganizationProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetOrganizationProfileOptions_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new OrganizationProfileOptionsQueryDTO { CountryId = 1 };

            var result = await Controller().GetOrganizationProfileOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationProfileService.GetOrganizationProfileOptionsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveOrganizationProfile_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new OrganizationProfileDTO { OrganizationName = "Org" };

            var result = await Controller().SaveOrganizationProfile(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationProfileService.SaveOrganizationProfileAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveOrganizationProfile_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.OrganizationStateNotInCountry };

            var result = await Controller().SaveOrganizationProfile(new OrganizationProfileDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
