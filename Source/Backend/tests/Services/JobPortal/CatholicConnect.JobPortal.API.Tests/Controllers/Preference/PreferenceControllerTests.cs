namespace CatholicConnect.JobPortal.API.Tests.Controllers.Preference
{
    /// <summary>
    /// Hand-written fake of IPreferenceService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePreferenceService: IPreferenceService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetPreferencesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPreferencesAsync()
        {
            Calls.Add(nameof(GetPreferencesAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPreferencePlacesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPreferencePlacesAsync(PreferencePlaceQueryDTO query)
        {
            Calls.Add(nameof(GetPreferencePlacesAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SavePreferencesAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePreferencesAsync(PreferencesDTO input)
        {
            Calls.Add(nameof(SavePreferencesAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="PreferenceController"/>: the class needs a token and a current Job Seeker; every action has its verb and catalog name, calls the
    /// service once with its argument and maps the service status to the HTTP answer.
    /// </summary>
    public class PreferenceControllerTests
    {
        private readonly FakePreferenceService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PreferenceController Controller()
        {
            return new PreferenceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(PreferenceController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(PreferenceController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(PreferenceController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(PreferenceController.GetPreferences), ApiActionName.JobPortal.GetPreferences, "GET")]
        [InlineData(nameof(PreferenceController.GetPreferencePlaces), ApiActionName.JobPortal.GetPreferencePlaces, "GET")]
        [InlineData(nameof(PreferenceController.SavePreferences), ApiActionName.JobPortal.SavePreferences, "PUT")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PreferenceController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(PreferenceController), action)).Name);
        }

        [Fact]
        public void SavePreferences_LimitsTheRequestSize()
        {
            Assert.Equal(PreferenceLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(PreferenceController), nameof(PreferenceController.SavePreferences)))).MaxRequestBodySize);
        }

        [Fact]
        public async Task GetPreferences_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetPreferences();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPreferenceService.GetPreferencesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetPreferencePlaces_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new PreferencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Parish, Search = "St" };

            var result = await Controller().GetPreferencePlaces(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SavePreferences_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new PreferencesDTO { OpenToWork = true };

            var result = await Controller().SavePreferences(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SavePreferences_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.OpenToWorkAdultsOnly };

            var result = await Controller().SavePreferences(new PreferencesDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }
    }
}
