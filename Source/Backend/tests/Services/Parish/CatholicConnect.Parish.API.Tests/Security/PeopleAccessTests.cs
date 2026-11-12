namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the phase 3 controllers: the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real FamilyController, FamilyTransferController, MemberController and MemberNoteController actions. A role without the right gets
    /// 403, Read Only can read but not write, Read/Write can do everything, and a request without a user gets 401 (the legacy controllers were anonymous and
    /// took the parish id from the browser). The archived list and the restore carry the Archive Users feature on the action, which wins over the class.
    /// </summary>
    public class PeopleAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(FamilyController), nameof(FamilyController.GetFamilies)),
            (typeof(FamilyController), nameof(FamilyController.GetFamily)),
            (typeof(FamilyController), nameof(FamilyController.GetFamilyOptions)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.GetTransferOptions)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyHistory)),
            (typeof(MemberController), nameof(MemberController.GetMembers)),
            (typeof(MemberController), nameof(MemberController.GetMember)),
            (typeof(MemberController), nameof(MemberController.GetMemberOptions)),
            (typeof(MemberController), nameof(MemberController.GetMemberPhoto)),
            (typeof(MemberController), nameof(MemberController.GetArchivedMembers)),
            (typeof(MemberNoteController), nameof(MemberNoteController.GetNotes)),
            (typeof(MemberNoteController), nameof(MemberNoteController.GetNote))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(FamilyController), nameof(FamilyController.SaveFamily)),
            (typeof(FamilyController), nameof(FamilyController.UpdateFamily)),
            (typeof(FamilyController), nameof(FamilyController.BulkUpdateFamilies)),
            (typeof(FamilyController), nameof(FamilyController.DeleteFamily)),
            (typeof(FamilyTransferController), nameof(FamilyTransferController.TransferFamily)),
            (typeof(MemberController), nameof(MemberController.SaveMember)),
            (typeof(MemberController), nameof(MemberController.UpdateMember)),
            (typeof(MemberController), nameof(MemberController.ArchiveMember)),
            (typeof(MemberController), nameof(MemberController.RestoreMember)),
            (typeof(MemberController), nameof(MemberController.DeleteMember)),
            (typeof(MemberNoteController), nameof(MemberNoteController.SaveNote)),
            (typeof(MemberNoteController), nameof(MemberNoteController.UpdateNote)),
            (typeof(MemberNoteController), nameof(MemberNoteController.DeleteNote))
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
        [InlineData(nameof(FamilyController))]
        [InlineData(nameof(FamilyTransferController))]
        [InlineData(nameof(MemberController))]
        [InlineData(nameof(MemberNoteController))]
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
