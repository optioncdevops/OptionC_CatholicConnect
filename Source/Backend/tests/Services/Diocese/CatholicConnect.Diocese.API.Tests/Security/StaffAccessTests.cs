namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Staff page at the filter level: the real FeatureAccessFilter runs against the attributes of the real StaffController actions and must ask the access
    /// check for the Staff feature, with write required exactly for the actions that change data (including the photo upload and removal), and must stop the action when the check refuses
    /// (Deny and Read Only on a write answer Forbidden; the decision itself is tested on AuthenticationService.CheckFeatureAccessAsync). No action is anonymous (the legacy delete was open to any user id).
    /// </summary>
    public class StaffAccessTests
    {
        private static readonly string[] _readActions =
        [
            nameof(StaffController.GetStaffMembers), nameof(StaffController.GetStaff), nameof(StaffController.GetStaffOptions), nameof(StaffController.GetStaffPhoto), nameof(StaffController.GetStaffSignature)
        ];

        private static readonly string[] _writeActions =
        [
            nameof(StaffController.SaveStaff), nameof(StaffController.UpdateStaff), nameof(StaffController.SaveStaffPhoto), nameof(StaffController.DeleteStaff), nameof(StaffController.DeleteStaffPhoto),
            nameof(StaffController.SaveStaffSignature), nameof(StaffController.DeleteStaffSignature)
        ];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the StaffController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the StaffController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private async Task<bool> Run(string action)
        {
            var controller = typeof(StaffController);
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
        public async Task ReadAction_AsksForTheStaffFeatureWithoutWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Staff, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheStaffFeatureWithWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Staff, true), _service.LastArgument);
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
        public void StaffController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(StaffController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void StaffController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StaffController), action));
            }

            Assert.Null(typeof(StaffController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(StaffController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
