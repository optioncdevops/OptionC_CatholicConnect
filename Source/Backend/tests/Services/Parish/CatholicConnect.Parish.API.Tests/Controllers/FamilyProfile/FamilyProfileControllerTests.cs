namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyProfile
{
    /// <summary>
    /// Tests for <see cref="FamilyProfileController"/>: the class is protected by the token and the Family Profile feature, the action is a GET that calls its
    /// service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyProfileControllerTests
    {
        private readonly FakeFamilyProfileService _service = new();

        private FamilyProfileController Controller()
        {
            return new FamilyProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamilyProfileFeature()
        {
            Assert.NotNull(typeof(FamilyProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.FamilyProfile, typeof(FamilyProfileController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void GetMyFamilyProfile_IsAGet()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyProfileController), nameof(FamilyProfileController.GetMyFamilyProfile)));
        }

        [Fact]
        public async Task GetMyFamilyProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyFamilyProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyProfileService.GetOwnFamilyAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyFamilyProfile_NoMember_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.MemberPortalNotAMember };

            var result = await Controller().GetMyFamilyProfile();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
