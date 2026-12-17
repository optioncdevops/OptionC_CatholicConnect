namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the General Settings page at the filter level: the real FeatureAccessFilter runs against the attributes of the real
    /// DioceseSettingController actions and must ask the access check for the GeneralSettings feature, with write required exactly for the actions that change
    /// data, and must stop the action when the check refuses (the legacy controller was anonymous: any diocese's settings and banners could be changed without
    /// a token). The decision itself (Deny, Read Only, Read/Write, no user) is tested on AuthenticationService.CheckFeatureAccessAsync.
    /// </summary>
    public class DioceseSettingAccessTests
    {
        private static readonly string[] _readActions = [nameof(DioceseSettingController.GetSetting), nameof(DioceseSettingController.GetBanner), nameof(DioceseSettingController.GetLogo), nameof(DioceseSettingController.GetSignature), nameof(DioceseSettingController.GetTimeZone)];
        private static readonly string[] _writeActions = [nameof(DioceseSettingController.SaveSetting), nameof(DioceseSettingController.SaveBanner), nameof(DioceseSettingController.SaveLogo), nameof(DioceseSettingController.SaveSignature), nameof(DioceseSettingController.DeleteBanner), nameof(DioceseSettingController.DeleteLogo), nameof(DioceseSettingController.DeleteSignature), nameof(DioceseSettingController.SaveTimeZone)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the DioceseSettingController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the DioceseSettingController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private async Task<bool> Run(string action)
        {
            var controller = typeof(DioceseSettingController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return ran;
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForTheGeneralSettingsFeatureWithoutWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.GeneralSettings, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheGeneralSettingsFeatureWithWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.GeneralSettings, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await Run(action);

            Assert.False(ran);
        }

        [Fact]
        public void DioceseSettingController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(DioceseSettingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void DioceseSettingController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(DioceseSettingController), action));
            }

            Assert.Null(typeof(DioceseSettingController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(DioceseSettingController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
