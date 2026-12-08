namespace CatholicConnect.Institution.API.Tests.Controllers.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileController"/>: authorized, guarded by the My Profile right, the verbs and body, and each action calls its service method once and maps the status.
    /// </summary>
    public class ProfileControllerTests
    {
        private readonly FakeProfileService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByMyProfile()
        {
            var type = typeof(ProfileController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.MyProfile, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(ProfileController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(ProfileController.UpdateProfile)));
            Assert.NotNull(type.GetMethod(nameof(ProfileController.UpdateProfile))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            }
        }

        [Fact]
        public async Task GetProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await ActionResults.WithContext(new ProfileController(_service)).GetProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.GetProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task UpdateProfile_PassesTheBodyAndMapsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new ProfileDTO { FirstName = "Ada", LastName = "Lee" };

            var result = await ActionResults.WithContext(new ProfileController(_service)).UpdateProfile(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
