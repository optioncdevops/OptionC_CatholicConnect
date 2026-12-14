namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the phase 6 request controllers: the real FeatureAccessFilter and AuthenticationService run against the attributes
    /// of the real SacramentRequestController and NotificationController. Listing, approving and rejecting need the right on Certificate Approvals (Read Only lists, only
    /// Read/Write decides; New Registrations until script 901); a request about an entry needs the right on its own register and Read Only is enough (ReadIsEnough), the
    /// right on Certificate Approvals not being asked; the notifications need no right; no action is anonymous.
    /// </summary>
    public class RequestAccessTests
    {
        private static readonly (string Action, ParishFeature Feature)[] _requestActions =
        [
            (nameof(SacramentRequestController.RequestBaptismEntry), ParishFeature.Baptism),
            (nameof(SacramentRequestController.RequestEucharistEntry), ParishFeature.Eucharist),
            (nameof(SacramentRequestController.RequestConfirmationEntry), ParishFeature.Confirmation),
            (nameof(SacramentRequestController.RequestMatrimonyEntry), ParishFeature.Matrimony),
            (nameof(SacramentRequestController.RequestFuneralEntry), ParishFeature.Funerals)
        ];

        private static readonly string[] _decisionActions = [nameof(SacramentRequestController.ApproveSacramentRequest), nameof(SacramentRequestController.RejectSacramentRequest)];

        private static readonly string[] _notificationActions =
        [
            nameof(NotificationController.GetNotifications),
            nameof(NotificationController.GetNotificationSummary),
            nameof(NotificationController.MarkNotificationRead),
            nameof(NotificationController.MarkAllNotificationsRead),
            nameof(NotificationController.DeleteNotification)
        ];

        /// <summary>Gets every request action with the feature of its register.</summary>
        public static TheoryData<string, ParishFeature> RequestActions { get; } = Requests();

        /// <summary>Gets the approve and reject actions.</summary>
        public static TheoryData<string> DecisionActions { get; } = [.. _decisionActions];

        /// <summary>Gets every action of the NotificationController.</summary>
        public static TheoryData<string> NotificationActions { get; } = [.. _notificationActions];

        private static TheoryData<string, ParishFeature> Requests()
        {
            var data = new TheoryData<string, ParishFeature>();
            foreach (var (action, feature) in _requestActions)
            {
                data.Add(action, feature);
            }

            return data;
        }

        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(Type controller, string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 10 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        [Theory]
        [MemberData(nameof(RequestActions))]
        public async Task RequestAction_ReadOnlyOnTheRegister_RunsAndChecksTheRegister(string action, ParishFeature feature)
        {
            var (ran, refusal, checkedFeature) = await Run(typeof(SacramentRequestController), action, feature, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        [Theory]
        [MemberData(nameof(RequestActions))]
        public async Task RequestAction_RightOnCertificateApprovalsOnly_Gets403(string action, ParishFeature feature)
        {
            Assert.NotEqual(ParishFeature.CertificateApprovals, feature);

            var (ran, refusal, _) = await Run(typeof(SacramentRequestController), action, ParishFeature.CertificateApprovals, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(RequestActions))]
        public async Task RequestAction_NoUser_Gets401(string action, ParishFeature feature)
        {
            var (ran, refusal, _) = await Run(typeof(SacramentRequestController), action, feature, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public async Task GetSacramentRequests_ReadOnlyOnCertificateApprovals_Runs()
        {
            var (ran, refusal, checkedFeature) = await Run(typeof(SacramentRequestController), nameof(SacramentRequestController.GetSacramentRequests), ParishFeature.CertificateApprovals, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.CertificateApprovals, checkedFeature);
        }

        [Fact]
        public async Task GetSacramentRequests_RightOnARegisterOnly_Gets403()
        {
            var (ran, refusal, _) = await Run(typeof(SacramentRequestController), nameof(SacramentRequestController.GetSacramentRequests), ParishFeature.Baptism, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(DecisionActions))]
        public async Task DecisionAction_ReadOnlyOnCertificateApprovals_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(typeof(SacramentRequestController), action, ParishFeature.CertificateApprovals, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(DecisionActions))]
        public async Task DecisionAction_ReadWriteOnCertificateApprovals_Runs(string action)
        {
            var (ran, refusal, _) = await Run(typeof(SacramentRequestController), action, ParishFeature.CertificateApprovals, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(NotificationActions))]
        public async Task NotificationAction_RoleWithoutAnyRight_Runs(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(typeof(NotificationController), action, ParishFeature.Dashboard, (int)AccessRight.Deny);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Null(checkedFeature);
        }

        [Fact]
        public async Task GetMySacramentRequests_RoleWithoutAnyRight_RunsWithoutAFeatureCheck()
        {
            var (ran, refusal, checkedFeature) = await Run(typeof(MySacramentRequestController), nameof(MySacramentRequestController.GetMySacramentRequests), ParishFeature.Dashboard, (int)AccessRight.Deny);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Null(checkedFeature);
        }

        [Fact]
        public void Controllers_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] requestActions = [.. typeof(SacramentRequestController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] notificationActions = [.. typeof(NotificationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] myRequestActions = [.. typeof(MySacramentRequestController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] coveredRequests = [nameof(SacramentRequestController.GetSacramentRequests), .. _decisionActions, .. _requestActions.Select(item => item.Action)];

            Assert.Equal(coveredRequests.Order(), requestActions.Order());
            Assert.Equal(_notificationActions.Order(), notificationActions.Order());
            Assert.Equal([nameof(MySacramentRequestController.GetMySacramentRequests)], myRequestActions);
            foreach (var controller in new[] { typeof(SacramentRequestController), typeof(NotificationController), typeof(MySacramentRequestController) })
            {
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            }
        }
    }
}
