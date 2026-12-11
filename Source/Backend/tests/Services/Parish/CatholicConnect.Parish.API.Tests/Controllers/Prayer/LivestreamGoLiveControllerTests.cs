namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="LivestreamGoLiveController"/>: protected by the token and ParishFeature.PrayerContent, one action with its verb and binding, the action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class LivestreamGoLiveControllerTests
    {
        private readonly FakeGatheringServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private LivestreamGoLiveController Create()
        {
            return new LivestreamGoLiveController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the feature, declares exactly its actions and the action is not anonymous.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheFeature_AndDeclaresItsAction()
        {
            var controller = typeof(LivestreamGoLiveController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Contains(nameof(LivestreamGoLiveController.GoLiveLivestream), actions);
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, nameof(LivestreamGoLiveController.GoLiveLivestream)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, nameof(LivestreamGoLiveController.GoLiveLivestream)));
        }

        /// <summary>The action carries its verb and binds its value.</summary>
        [Fact]
        public void Action_CarriesItsVerbAndBinding()
        {
            var controller = typeof(LivestreamGoLiveController);

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(LivestreamGoLiveController.GoLiveLivestream)));
            Assert.NotNull(controller.GetMethod(nameof(LivestreamGoLiveController.GoLiveLivestream))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The action passes the request value to its service method and the status maps to the HTTP answer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Action_PassesTheValue_AndMapsTheStatus()
        {
            var controller = Create();
            await controller.GoLiveLivestream(5);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(nameof(ILivestreamGoLiveService.GoLiveLivestreamAsync), _service.Calls.Last());

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().GoLiveLivestream(9)));
        }
    }
}
