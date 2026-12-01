namespace CatholicConnect.Donor.API.Tests.Controllers.Lookup
{
    /// <summary>
    /// Tests for <see cref="LookupController"/>: a token is required, the Admin and the Donor may read the lists (the SuperAdmin role was retired, script 070), each action is a GET that calls
    /// its service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class LookupControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_NeedsATokenAndAllowsAdminAndDonor()
        {
            Assert.NotNull(typeof(LookupController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(LookupController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Admin, DonorRole.Donor], typeof(LookupController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Theory]
        [InlineData(nameof(LookupController.GetStates))]
        [InlineData(nameof(LookupController.GetCountries))]
        [InlineData(nameof(LookupController.GetRelationTypes))]
        public void Actions_AreGets(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LookupController), action));
        }

        [Fact]
        public async Task GetStates_ServiceSucceeds_ReturnsOk()
        {
            var result = await new LookupController(_service).GetStates();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILookupService.GetStatesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetCountries_ServiceSucceeds_ReturnsOk()
        {
            var result = await new LookupController(_service).GetCountries();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILookupService.GetCountriesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetRelationTypes_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new LookupController(_service).GetRelationTypes();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILookupService.GetRelationTypesAsync)], _service.Calls);
        }
    }
}
