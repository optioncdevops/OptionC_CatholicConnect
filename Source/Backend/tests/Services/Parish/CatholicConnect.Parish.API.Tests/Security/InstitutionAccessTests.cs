namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the institution register controllers of the Parish portal (phase IN1, feature 100): the real FeatureAccessFilter and
    /// AuthenticationService run against the attributes of the real InstitutionController and InstitutionParishController actions. A role without the right gets 403, Read
    /// Only can read but not write, Read/Write can do everything, and a request without a user (anonymous) gets 401.
    /// </summary>
    public class InstitutionAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitutions)),
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitutionOptions)),
            (typeof(InstitutionController), nameof(InstitutionController.GetSimilarInstitutions)),
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitutionAdministrators)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.GetSupportingParishes))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(InstitutionController), nameof(InstitutionController.SaveInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.UpdateInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.CloseInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.ReopenInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.RevokeInstitutionAdministrator)),
            (typeof(InstitutionController), nameof(InstitutionController.ReplaceInstitutionAdministrator)),
            (typeof(InstitutionController), nameof(InstitutionController.DeleteInstitution)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.SaveSupportingParish)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.EndSupportingParish)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.DeleteSupportingParish))
        ];

        /// <summary>Gets every read action as controller name and action name.</summary>
        public static TheoryData<string, string> ReadActions { get; } = Data(_readActions);

        /// <summary>Gets every write action as controller name and action name.</summary>
        public static TheoryData<string, string> WriteActions { get; } = Data(_writeActions);

        private static TheoryData<string, string> Data((Type Controller, string Action)[] actions)
        {
            var data = new TheoryData<string, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller.Name, action);
            }

            return data;
        }

        private static Type ControllerOf(string name)
        {
            return _readActions.Concat(_writeActions).First(item => item.Controller.Name == name).Controller;
        }

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string controllerName, string action, int accessRight, int userId = 7)
        {
            var controller = ControllerOf(controllerName);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var service = new AuthenticationService(new FakeAccessRepository(accessRight), new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 7 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_Runs(string controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(string controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_Runs(string controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(string controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Theory]
        [InlineData(nameof(InstitutionController))]
        [InlineData(nameof(InstitutionParishController))]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous(string controllerName)
        {
            var controller = ControllerOf(controllerName);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] covered = [.. _readActions.Concat(_writeActions).Where(item => item.Controller == controller).Select(item => item.Action)];

            Assert.Equal(covered.Order(), actions.Order());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }
    }
}
