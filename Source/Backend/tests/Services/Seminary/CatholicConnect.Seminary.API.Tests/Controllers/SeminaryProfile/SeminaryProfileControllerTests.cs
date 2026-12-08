namespace CatholicConnect.Seminary.API.Tests.Controllers.SeminaryProfile
{
    /// <summary>
    /// Tests for <see cref="SeminaryProfileController"/>: the class needs a token and the right on its feature; every change also needs the Administration group and no read does; each action calls its
    /// service method once with the bound value, and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class SeminaryProfileControllerTests
    {
        private readonly FakeSetupServices _services = new();

        private static T WithContext<T>(T controller)
            where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnItsFeature()
        {
            ControllerAccess.AssertClassAccess(typeof(SeminaryProfileController), SeminaryFeature.SeminaryProfile);
        }

        [Fact]
        public void EveryChange_NeedsTheAdministrationGroup_AndNoReadDoes()
        {
            ControllerAccess.AssertEveryChangeNeedsGroup(typeof(SeminaryProfileController), SeminaryFeature.SeminaryProfile, PermissionGroup.Administration);
        }

        [Fact]
        public async Task UpdateProfile_PassesTheBodyAndAnswersTheStatus()
        {
            _services.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = SeminaryMessages.SeminaryNameExists };
            var input = new SeminaryProfileDTO { Name = "St. Mary" };

            var result = await WithContext(new SeminaryProfileController(_services)).UpdateProfile(input);

            Assert.Equal(StatusCodes.Status409Conflict, StatusOf(result));
            Assert.Equal((nameof(ISeminaryProfileService.UpdateAsync), (object?)input), Assert.Single(_services.Calls));
        }

        [Fact]
        public async Task GetProfile_CallsTheService()
        {
            var result = await WithContext(new SeminaryProfileController(_services)).GetProfile();

            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
            Assert.Equal(nameof(ISeminaryProfileService.GetAsync), Assert.Single(_services.Calls).Method);
        }

    }
}
