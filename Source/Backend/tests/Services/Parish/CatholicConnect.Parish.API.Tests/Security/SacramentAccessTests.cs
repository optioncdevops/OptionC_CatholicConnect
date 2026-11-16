namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the sacramental register controllers of phase 5: the real FeatureAccessFilter and AuthenticationService run
    /// against the attributes of the real BaptismController, EucharistController, ConfirmationController, MatrimonyController,
    /// AnointingController, FuneralController and the four register import controller actions. A role without the right gets 403, Read Only
    /// can read (the certificate included) but not write, Read/Write can do everything, and a request without a user gets 401 (the legacy BaptismController,
    /// ConfirmationController and the certificate controller were anonymous).
    /// </summary>
    public class SacramentAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(BaptismController), nameof(BaptismController.GetBaptisms)),
            (typeof(BaptismController), nameof(BaptismController.GetBaptism)),
            (typeof(BaptismController), nameof(BaptismController.GetBaptismOptions)),
            (typeof(BaptismController), nameof(BaptismController.SearchBaptismMembers)),
            (typeof(BaptismController), nameof(BaptismController.GetBaptismMember)),
            (typeof(BaptismController), nameof(BaptismController.GetBaptismCertificate)),
            (typeof(EucharistController), nameof(EucharistController.GetEucharists)),
            (typeof(EucharistController), nameof(EucharistController.GetEucharist)),
            (typeof(EucharistController), nameof(EucharistController.GetEucharistOptions)),
            (typeof(EucharistController), nameof(EucharistController.SearchEucharistMembers)),
            (typeof(EucharistController), nameof(EucharistController.GetEucharistMember)),
            (typeof(EucharistController), nameof(EucharistController.GetEucharistCertificate)),
            (typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmations)),
            (typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmation)),
            (typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmationOptions)),
            (typeof(ConfirmationController), nameof(ConfirmationController.SearchConfirmationMembers)),
            (typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmationMember)),
            (typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmationCertificate)),
            (typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonies)),
            (typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimony)),
            (typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonyOptions)),
            (typeof(MatrimonyController), nameof(MatrimonyController.SearchMatrimonyMembers)),
            (typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonyMember)),
            (typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonyCertificate)),
            (typeof(AnointingController), nameof(AnointingController.GetAnointings)),
            (typeof(AnointingController), nameof(AnointingController.GetAnointing)),
            (typeof(AnointingController), nameof(AnointingController.GetAnointingOptions)),
            (typeof(AnointingController), nameof(AnointingController.SearchAnointingMembers)),
            (typeof(AnointingController), nameof(AnointingController.GetAnointingMember)),
            (typeof(FuneralController), nameof(FuneralController.GetFunerals)),
            (typeof(FuneralController), nameof(FuneralController.GetFuneral)),
            (typeof(FuneralController), nameof(FuneralController.GetFuneralOptions)),
            (typeof(FuneralController), nameof(FuneralController.SearchFuneralMembers)),
            (typeof(FuneralController), nameof(FuneralController.GetFuneralMember)),
            (typeof(FuneralController), nameof(FuneralController.GetFuneralCertificate)),
            (typeof(BaptismImportController), nameof(BaptismImportController.GetBaptismTemplate)),
            (typeof(BaptismImportController), nameof(BaptismImportController.GetBaptismImport)),
            (typeof(BaptismImportController), nameof(BaptismImportController.GetBaptismImportRows)),
            (typeof(EucharistImportController), nameof(EucharistImportController.GetEucharistTemplate)),
            (typeof(EucharistImportController), nameof(EucharistImportController.GetEucharistImport)),
            (typeof(EucharistImportController), nameof(EucharistImportController.GetEucharistImportRows)),
            (typeof(ConfirmationImportController), nameof(ConfirmationImportController.GetConfirmationTemplate)),
            (typeof(ConfirmationImportController), nameof(ConfirmationImportController.GetConfirmationImport)),
            (typeof(ConfirmationImportController), nameof(ConfirmationImportController.GetConfirmationImportRows)),
            (typeof(MatrimonyImportController), nameof(MatrimonyImportController.GetMatrimonyTemplate)),
            (typeof(MatrimonyImportController), nameof(MatrimonyImportController.GetMatrimonyImport)),
            (typeof(MatrimonyImportController), nameof(MatrimonyImportController.GetMatrimonyImportRows))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(BaptismController), nameof(BaptismController.SaveBaptism)),
            (typeof(BaptismController), nameof(BaptismController.UpdateBaptism)),
            (typeof(BaptismController), nameof(BaptismController.DeleteBaptism)),
            (typeof(EucharistController), nameof(EucharistController.SaveEucharist)),
            (typeof(EucharistController), nameof(EucharistController.UpdateEucharist)),
            (typeof(EucharistController), nameof(EucharistController.DeleteEucharist)),
            (typeof(ConfirmationController), nameof(ConfirmationController.SaveConfirmation)),
            (typeof(ConfirmationController), nameof(ConfirmationController.UpdateConfirmation)),
            (typeof(ConfirmationController), nameof(ConfirmationController.DeleteConfirmation)),
            (typeof(MatrimonyController), nameof(MatrimonyController.SaveMatrimony)),
            (typeof(MatrimonyController), nameof(MatrimonyController.UpdateMatrimony)),
            (typeof(MatrimonyController), nameof(MatrimonyController.DeleteMatrimony)),
            (typeof(AnointingController), nameof(AnointingController.SaveAnointing)),
            (typeof(AnointingController), nameof(AnointingController.UpdateAnointing)),
            (typeof(AnointingController), nameof(AnointingController.DeleteAnointing)),
            (typeof(FuneralController), nameof(FuneralController.SaveFuneral)),
            (typeof(FuneralController), nameof(FuneralController.UpdateFuneral)),
            (typeof(FuneralController), nameof(FuneralController.DeleteFuneral)),
            (typeof(BaptismImportController), nameof(BaptismImportController.UploadBaptismFile)),
            (typeof(BaptismImportController), nameof(BaptismImportController.ConfirmBaptismImport)),
            (typeof(BaptismImportController), nameof(BaptismImportController.DiscardBaptismImport)),
            (typeof(EucharistImportController), nameof(EucharistImportController.UploadEucharistFile)),
            (typeof(EucharistImportController), nameof(EucharistImportController.ConfirmEucharistImport)),
            (typeof(EucharistImportController), nameof(EucharistImportController.DiscardEucharistImport)),
            (typeof(ConfirmationImportController), nameof(ConfirmationImportController.UploadConfirmationFile)),
            (typeof(ConfirmationImportController), nameof(ConfirmationImportController.ConfirmConfirmationImport)),
            (typeof(ConfirmationImportController), nameof(ConfirmationImportController.DiscardConfirmationImport)),
            (typeof(MatrimonyImportController), nameof(MatrimonyImportController.UploadMatrimonyFile)),
            (typeof(MatrimonyImportController), nameof(MatrimonyImportController.ConfirmMatrimonyImport)),
            (typeof(MatrimonyImportController), nameof(MatrimonyImportController.DiscardMatrimonyImport))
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
        [InlineData(nameof(BaptismController))]
        [InlineData(nameof(EucharistController))]
        [InlineData(nameof(ConfirmationController))]
        [InlineData(nameof(MatrimonyController))]
        [InlineData(nameof(AnointingController))]
        [InlineData(nameof(FuneralController))]
        [InlineData(nameof(BaptismImportController))]
        [InlineData(nameof(EucharistImportController))]
        [InlineData(nameof(ConfirmationImportController))]
        [InlineData(nameof(MatrimonyImportController))]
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
