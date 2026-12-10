namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of MyFamilyTransferController (feature 306), FamilyTransferController (feature 307) and FamilyTransferHistoryController (feature 5, script 855): the real FeatureAccessFilter and
    /// AuthenticationService run against the attributes of the real actions. A role without the right gets 403, Read Only can read but not write, Read/Write
    /// can do everything, and a request without a user gets 401.
    /// </summary>
    public class FamilyTransferAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.GetMyFamilyTransfers)),
            (typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.GetMyFamilyTransfer)),
            (typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.GetMyFamilyTransferDestinations)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyTransfers)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyTransferDestinations)),
            (typeof(FamilyTransferHistoryController), nameof(FamilyTransferHistoryController.GetFamilyTransferHistory))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.SaveMyFamilyTransfer)),
            (typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.UpdateMyFamilyTransfer)),
            (typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.CancelMyFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.SaveFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.UpdateFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.CancelFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.ApproveFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.ReturnFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.RejectFamilyTransfer)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.AcceptFamilyTransfer))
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
        [InlineData(nameof(MyFamilyTransferController))]
        [InlineData(nameof(FamilyTransferController))]
        [InlineData(nameof(FamilyTransferHistoryController))]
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
