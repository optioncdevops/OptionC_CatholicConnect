namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Lookup
{
    /// <summary>
    /// Tests for <see cref="LookupController"/>: signed in is enough (no menu feature), each action calls its service method once and maps the status.
    /// </summary>
    public class LookupControllerTests
    {
        private readonly FakeLookupService _service = new();

        [Fact]
        public void Class_RequiresATokenButNoFeature()
        {
            Assert.NotNull(typeof(LookupController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(LookupController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(LookupController), nameof(LookupController.GetCountries)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(LookupController), nameof(LookupController.GetStates)));
        }

        [Fact]
        public void Actions_AreGetActions()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LookupController), nameof(LookupController.GetCountries)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LookupController), nameof(LookupController.GetStates)));
        }

        [Fact]
        public async Task GetCountries_ServiceSucceeds_ReturnsOk()
        {
            var result = await new LookupController(_service).GetCountries();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILookupService.GetCountryListAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetStates_ServiceSucceeds_ReturnsOkAndPassesTheCountry()
        {
            var result = await new LookupController(_service).GetStates(2);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILookupService.GetStateListAsync)], _service.Calls);
            Assert.Equal(2, _service.ReceivedCountryId);
        }

        [Fact]
        public async Task GetStates_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new LookupController(_service).GetStates(2);

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetCountries_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new LookupController(_service).GetCountries();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(404)]
        [InlineData(422)]
        public async Task GetStates_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new LookupController(_service).GetStates(2);

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
