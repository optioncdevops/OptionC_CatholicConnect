namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the diocese Report Settings page at the filter level: the real FeatureAccessFilter runs against the attributes of the
    /// real CertificateTemplateController actions and must ask the access check for the ReportSettings feature (76, script 925), with write required exactly for
    /// the actions that change data, and must stop the action when the check refuses. The decision itself is tested on AuthenticationService.CheckFeatureAccessAsync.
    /// </summary>
    public class CertificateTemplateAccessTests
    {
        private static readonly string[] _readActions = [nameof(CertificateTemplateController.GetCertificateTemplates), nameof(CertificateTemplateController.GetCertificateTemplateBanner)];
        private static readonly string[] _writeActions = [nameof(CertificateTemplateController.CreateCertificateTemplate), nameof(CertificateTemplateController.UpdateCertificateTemplate), nameof(CertificateTemplateController.SetCertificateTemplateForAllParishes), nameof(CertificateTemplateController.DeleteCertificateTemplate), nameof(CertificateTemplateController.ClearCertificateTemplateForAllParishes)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the CertificateTemplateController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the CertificateTemplateController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private async Task<bool> Run(string action)
        {
            var controller = typeof(CertificateTemplateController);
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
        public async Task ReadAction_AsksForTheReportSettingsFeatureWithoutWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.ReportSettings, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheReportSettingsFeatureWithWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.ReportSettings, true), _service.LastArgument);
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
        public void CertificateTemplateController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(CertificateTemplateController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void CertificateTemplateController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(CertificateTemplateController), action));
            }

            Assert.Null(typeof(CertificateTemplateController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(CertificateTemplateController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
