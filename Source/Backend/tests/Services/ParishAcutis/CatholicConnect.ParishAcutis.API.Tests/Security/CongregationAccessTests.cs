namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the congregation master and the request review: the real FeatureAccessFilter and AuthenticationService run
    /// against the attributes of the real CongregationController, CongregationProvinceController, CongregationRequestController and CongregationUserController actions. A role without the
    /// right gets 403, Read Only can read but not write, Read/Write can do everything, and a request without a user gets 401 (phase RC0 case T16 at unit level).
    /// </summary>
    public class CongregationAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(CongregationController), nameof(CongregationController.GetCongregations)),
            (typeof(CongregationController), nameof(CongregationController.GetCongregation)),
            (typeof(CongregationController), nameof(CongregationController.GetCongregationOptions)),
            (typeof(CongregationController), nameof(CongregationController.GetCongregationLogo)),
            (typeof(CongregationProvinceController), nameof(CongregationProvinceController.GetProvinces)),
            (typeof(CongregationProvinceController), nameof(CongregationProvinceController.GetProvince)),
            (typeof(CongregationRequestController), nameof(CongregationRequestController.GetRequests)),
            (typeof(CongregationRequestController), nameof(CongregationRequestController.GetRequest)),
            (typeof(CongregationUserController), nameof(CongregationUserController.GetUsers))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(CongregationController), nameof(CongregationController.SaveCongregation)),
            (typeof(CongregationController), nameof(CongregationController.UpdateCongregation)),
            (typeof(CongregationController), nameof(CongregationController.SaveCongregationLogo)),
            (typeof(CongregationController), nameof(CongregationController.DeleteCongregation)),
            (typeof(CongregationController), nameof(CongregationController.DeleteCongregationLogo)),
            (typeof(CongregationProvinceController), nameof(CongregationProvinceController.SaveProvince)),
            (typeof(CongregationProvinceController), nameof(CongregationProvinceController.UpdateProvince)),
            (typeof(CongregationProvinceController), nameof(CongregationProvinceController.DeleteProvince)),
            (typeof(CongregationRequestController), nameof(CongregationRequestController.ApproveRequest)),
            (typeof(CongregationRequestController), nameof(CongregationRequestController.RejectRequest)),
            (typeof(CongregationUserController), nameof(CongregationUserController.SaveUser)),
            (typeof(CongregationUserController), nameof(CongregationUserController.UpdateUser)),
            (typeof(CongregationUserController), nameof(CongregationUserController.DeactivateUser)),
            (typeof(CongregationUserController), nameof(CongregationUserController.ResetUserPassword))
        ];

        /// <summary>Gets every read action of the three controllers.</summary>
        public static TheoryData<Type, string> ReadActions { get; } = Data(_readActions);

        /// <summary>Gets every write action of the three controllers.</summary>
        public static TheoryData<Type, string> WriteActions { get; } = Data(_writeActions);

        /// <summary>Turns the action list into theory rows.</summary>
        /// <param name="actions">The controller and action pairs.</param>
        /// <returns>The theory rows.</returns>
        public static TheoryData<Type, string> Data((Type Controller, string Action)[] actions)
        {
            ArgumentNullException.ThrowIfNull(actions);
            var data = new TheoryData<Type, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller, action);
            }

            return data;
        }

        private static async Task<(bool Ran, ObjectResult? Refusal, int FeatureId)> Run(Type controller, string action, int accessRight, int userId = 7)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeAccessRepository(accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UnusedFileHandlerService(), new UserContextData { UserId = userId, RoleId = 1 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, (int)metadata.OfType<FeatureAccessAttribute>().Last().Feature);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, _) = await Run(controller, action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_Runs(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, _) = await Run(controller, action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, _) = await Run(controller, action, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_RunsOnItsOwnFeature(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, featureId) = await Run(controller, action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal(controller == typeof(CongregationRequestController) ? (int)ParishAcutisFeature.CongregationRequests : (int)ParishAcutisFeature.Congregations, featureId);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, _) = await Run(controller, action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void Features_MatchTheMenuIdsOfScript482()
        {
            Assert.Equal(12, (int)ParishAcutisFeature.Congregations);
            Assert.Equal(13, (int)ParishAcutisFeature.CongregationRequests);
        }

        [Fact]
        public void CongregationUserController_IsGuardedByTheCongregationsFeature()
        {
            var attribute = typeof(CongregationUserController).GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(ParishAcutisFeature.Congregations, attribute.Feature);
        }

        [Fact]
        public void Controllers_EveryPublicActionIsCoveredByTheTests()
        {
            foreach (var controller in new[] { typeof(CongregationController), typeof(CongregationProvinceController), typeof(CongregationRequestController), typeof(CongregationUserController) })
            {
                string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
                string[] covered = [.. _readActions.Concat(_writeActions).Where(pair => pair.Controller == controller).Select(pair => pair.Action)];

                Assert.Equal(covered.Order(), actions.Order());
            }
        }

        [Fact]
        public void Controllers_NoActionIsAnonymous()
        {
            foreach (var (controller, action) in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            }
        }
    }
}
