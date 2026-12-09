namespace CatholicConnect.Institution.API.Tests.Security
{
    /// <summary>
    /// Access tests of the IN5 staff tracking (Safe Environment 11, Licences And Certifications 12, Role History / Recognition / Exit on Staff 3, Compliance Renewals 6):
    /// FeatureAccessFilter, fed with the real attributes of each action, asks the fresh check for the action's feature and for write access on every verb that is not GET, and
    /// a refusal answers 401 / 403 without running the action. The rights themselves are tested in AuthenticationServiceTests.
    /// </summary>
    public class StaffTrackingAccessTests
    {
        private readonly FakeAuthenticationService _service = new();

        private static ActionExecutingContext Context(Type controller, string action)
        {
            var method = controller.GetMethod(action)!;
            string verb = method.GetCustomAttributes<HttpMethodAttribute>().Single().HttpMethods.Single();
            var http = new DefaultHttpContext();
            http.Request.Method = verb;
            var metadata = controller.GetCustomAttributes(true).Concat(method.GetCustomAttributes(true)).ToList();
            var actionContext = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata });
            return new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), new object());
        }

        public static TheoryData<Type, string, InstitutionFeature, bool> Actions => new()
        {
            { typeof(SafeEnvironmentController), nameof(SafeEnvironmentController.GetSafeEnvironment), InstitutionFeature.SafeEnvironment, false },
            { typeof(SafeEnvironmentController), nameof(SafeEnvironmentController.GetSafeEnvironmentFile), InstitutionFeature.SafeEnvironment, false },
            { typeof(SafeEnvironmentController), nameof(SafeEnvironmentController.SaveSafeEnvironment), InstitutionFeature.SafeEnvironment, true },
            { typeof(SafeEnvironmentController), nameof(SafeEnvironmentController.UpdateSafeEnvironment), InstitutionFeature.SafeEnvironment, true },
            { typeof(SafeEnvironmentController), nameof(SafeEnvironmentController.DeleteSafeEnvironment), InstitutionFeature.SafeEnvironment, true },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.GetStaffCredentials), InstitutionFeature.Credentials, false },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.GetStaffCredentialById), InstitutionFeature.Credentials, false },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.GetCredentialTypes), InstitutionFeature.Credentials, false },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.GetStaffCredentialFile), InstitutionFeature.Credentials, false },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.SaveStaffCredential), InstitutionFeature.Credentials, true },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.UpdateStaffCredential), InstitutionFeature.Credentials, true },
            { typeof(StaffCredentialController), nameof(StaffCredentialController.DeleteStaffCredential), InstitutionFeature.Credentials, true },
            { typeof(StaffRecognitionController), nameof(StaffRecognitionController.GetServiceRecord), InstitutionFeature.Staff, false },
            { typeof(StaffRecognitionController), nameof(StaffRecognitionController.GetStaffRecognitions), InstitutionFeature.Staff, false },
            { typeof(StaffRecognitionController), nameof(StaffRecognitionController.GetStaffRecognitionById), InstitutionFeature.Staff, false },
            { typeof(StaffRecognitionController), nameof(StaffRecognitionController.SaveStaffRecognition), InstitutionFeature.Staff, true },
            { typeof(StaffRecognitionController), nameof(StaffRecognitionController.UpdateStaffRecognition), InstitutionFeature.Staff, true },
            { typeof(StaffRecognitionController), nameof(StaffRecognitionController.DeleteStaffRecognition), InstitutionFeature.Staff, true },
            { typeof(StaffExitController), nameof(StaffExitController.GetStaffExit), InstitutionFeature.Staff, false },
            { typeof(StaffExitController), nameof(StaffExitController.GetExitReasons), InstitutionFeature.Staff, false },
            { typeof(StaffExitController), nameof(StaffExitController.SaveStaffExit), InstitutionFeature.Staff, true },
            { typeof(StaffExitController), nameof(StaffExitController.UpdateStaffExit), InstitutionFeature.Staff, true },
            { typeof(ComplianceRenewalController), nameof(ComplianceRenewalController.GetComplianceRenewals), InstitutionFeature.ComplianceRenewals, false },
            { typeof(ComplianceRenewalController), nameof(ComplianceRenewalController.GetComplianceSummary), InstitutionFeature.ComplianceRenewals, false }
        };

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Filter_AsksForTheActionsFeatureAndWriteOnEveryChange(Type controller, string action, InstitutionFeature feature, bool write)
        {
            ArgumentNullException.ThrowIfNull(controller);
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(controller, action), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            var request = Assert.Single(_service.CheckedRequests);
            Assert.Equal(feature, request.Feature);
            Assert.Equal(write, request.RequiresWrite);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden)]
        [InlineData(ErrorCodes.UnAuthorized)]
        public async Task Filter_NoRightOnSafeEnvironment_IsRefusedWithoutRunningTheAction(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Forbidden };
            var context = Context(typeof(SafeEnvironmentController), nameof(SafeEnvironmentController.GetSafeEnvironmentFile));
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.False(ran);
            Assert.Equal(status, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }
    }
}
