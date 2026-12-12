namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="VideoController"/>: protected by the token and the Prayer Wall feature (131), one POST action that reads the JSON body, carries no parish or user, and maps 200 and 404.
    /// </summary>
    public class VideoControllerTests
    {
        private readonly FakeLivestreamServices _service = new();

        /// <summary>The controller requires a token and the Prayer Wall feature and declares only SaveVideoProgress, a POST that binds the body.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresOnlySaveVideoProgress()
        {
            var controller = typeof(VideoController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(VideoController.SaveVideoProgress)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(VideoController.SaveVideoProgress)));
            Assert.NotNull(controller.GetMethod(nameof(VideoController.SaveVideoProgress))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.Equal(["Id", "Status"], typeof(VideoProgressDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>The action passes the body to the service and maps 200 and 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveVideoProgress_PassesTheBody_AndMapsTheStatus()
        {
            var controller = new VideoController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var body = new VideoProgressDTO { Id = 3, Status = 2 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveVideoProgress(body)));
            Assert.Same(body, _service.LastArgument);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.VideoNotFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.SaveVideoProgress(body)));
        }
    }
}
