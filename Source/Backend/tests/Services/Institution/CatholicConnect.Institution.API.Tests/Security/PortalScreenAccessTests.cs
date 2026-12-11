namespace CatholicConnect.Institution.API.Tests.Security
{
    /// <summary>
    /// Access tests of the IN3 screens of helper A (Institution Profile, Job Roles, Documents): FeatureAccessFilter, fed with the real attributes of each action, asks the fresh
    /// check for the action's feature and for write access on every verb that is not GET (so a View-only account cannot write), and a refusal (a Staff member without access, or
    /// View on a write) answers 401 / 403 without running the action. The right itself (Deny, Read Only, Read/Write per role and per staff access) is tested in
    /// AuthenticationServiceTests.CheckFeatureAccess_FollowsTheRightAndTheVerb.
    /// </summary>
    public class PortalScreenAccessTests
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
            { typeof(InstitutionController), nameof(InstitutionController.GetInstitutionProfile), InstitutionFeature.InstitutionProfile, false },
            { typeof(InstitutionController), nameof(InstitutionController.GetInstitutionOptions), InstitutionFeature.InstitutionProfile, false },
            { typeof(InstitutionController), nameof(InstitutionController.GetInstitutionLogo), InstitutionFeature.InstitutionProfile, false },
            { typeof(InstitutionController), nameof(InstitutionController.UpdateInstitutionProfile), InstitutionFeature.InstitutionProfile, true },
            { typeof(JobRoleController), nameof(JobRoleController.GetJobRoles), InstitutionFeature.JobRoles, false },
            { typeof(JobRoleController), nameof(JobRoleController.GetJobRoleById), InstitutionFeature.JobRoles, false },
            { typeof(JobRoleController), nameof(JobRoleController.GetJobRoleOptions), InstitutionFeature.Staff, false },
            { typeof(JobRoleController), nameof(JobRoleController.GetJobRoleCategories), InstitutionFeature.JobRoles, false },
            { typeof(JobRoleController), nameof(JobRoleController.SaveJobRole), InstitutionFeature.JobRoles, true },
            { typeof(JobRoleController), nameof(JobRoleController.UpdateJobRole), InstitutionFeature.JobRoles, true },
            { typeof(JobRoleController), nameof(JobRoleController.DeleteJobRole), InstitutionFeature.JobRoles, true },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.GetDocuments), InstitutionFeature.Documents, false },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.GetDocumentById), InstitutionFeature.Documents, false },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.GetDocumentTypes), InstitutionFeature.Documents, false },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.GetDocumentFile), InstitutionFeature.Documents, false },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.SaveDocument), InstitutionFeature.Documents, true },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.UpdateDocument), InstitutionFeature.Documents, true },
            { typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.DeleteDocument), InstitutionFeature.Documents, true }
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
        public async Task Filter_StaffWithoutAccessOrViewOnAWrite_IsRefusedWithoutRunningTheAction(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Forbidden };
            var context = Context(typeof(InstitutionDocumentController), nameof(InstitutionDocumentController.DeleteDocument));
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
