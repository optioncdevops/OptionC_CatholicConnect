namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the support data pages: the real FeatureAccessFilter and AuthenticationService run against the attributes
    /// of the real SupportDataController actions. A role without the right gets 403, Read Only can read but not write, Read/Write can do everything, the
    /// right is the one of the node the request names, and a request without a user gets 401.
    /// </summary>
    public class SupportDataAccessTests
    {
        private static readonly string[] _nodeReadActions = [nameof(SupportDataController.GetSupportData), nameof(SupportDataController.GetSupportDataById)];
        private static readonly string[] _nodeWriteActions = [nameof(SupportDataController.SaveSupportData), nameof(SupportDataController.UpdateSupportData), nameof(SupportDataController.DeleteSupportData)];
        private static readonly string[] _globalActions = [nameof(SupportDataController.GetCountries), nameof(SupportDataController.GetStates)];

        /// <summary>Gets every node read action.</summary>
        public static TheoryData<string> NodeReadActions { get; } = [.. _nodeReadActions];

        /// <summary>Gets every node write action.</summary>
        public static TheoryData<string> NodeWriteActions { get; } = [.. _nodeWriteActions];

        /// <summary>Gets the country and state actions.</summary>
        public static TheoryData<string> GlobalActions { get; } = [.. _globalActions];

        private static async Task<(bool Ran, ObjectResult? Refusal, List<int> Asked)> Run(string action, int node, Dictionary<int, int> rights, int userId = 7)
        {
            var controller = typeof(SupportDataController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var arguments = new Dictionary<string, object?> { ["key"] = new SupportDataKeyDTO { NodeId = node, Id = 1 } };
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], arguments, new object());
            var repository = new FakeAccessRepository();
            foreach (var right in rights)
            {
                repository.Rights[right.Key] = right.Value;
            }

            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 7 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.Asked);
        }

        [Theory]
        [InlineData(1, (int)EventFeature.Locations)]
        [InlineData(2, (int)EventFeature.Categories)]
        [InlineData(3, (int)EventFeature.EventTypes)]
        [InlineData(4, (int)EventFeature.Statuses)]
        [InlineData(5, (int)EventFeature.OfferTypes)]
        [InlineData(6, (int)EventFeature.PaymentTypes)]
        [InlineData(7, (int)EventFeature.TaskCategories)]
        [InlineData(8, (int)EventFeature.TicketTypes)]
        [InlineData(9, (int)EventFeature.BudgetCategories)]
        [InlineData(10, (int)EventFeature.SponsorshipTypes)]
        [InlineData(11, (int)EventFeature.ContactCategories)]
        public async Task NodeAction_ChecksTheFeatureOfTheNode(int node, int feature)
        {
            var (ran, _, asked) = await Run(nameof(SupportDataController.GetSupportDataById), node, new Dictionary<int, int> { [feature] = (int)AccessRight.ReadOnly });

            Assert.True(ran);
            Assert.Equal([feature], asked);
        }

        [Fact]
        public async Task NodeAction_RightOnAnotherNodeOnly_IsRefused()
        {
            var (ran, refusal, _) = await Run(nameof(SupportDataController.SaveSupportData), (int)SupportDataNode.Category, new Dictionary<int, int> { [(int)EventFeature.Locations] = (int)AccessRight.ReadWrite });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(NodeReadActions))]
        [MemberData(nameof(NodeWriteActions))]
        public async Task NodeAction_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, []);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(NodeReadActions))]
        public async Task NodeReadAction_ReadOnlyRole_Runs(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, new Dictionary<int, int> { [(int)EventFeature.Locations] = (int)AccessRight.ReadOnly });

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(NodeWriteActions))]
        public async Task NodeWriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, new Dictionary<int, int> { [(int)EventFeature.Locations] = (int)AccessRight.ReadOnly });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(NodeReadActions))]
        [MemberData(nameof(NodeWriteActions))]
        public async Task NodeAction_ReadWriteRole_Runs(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, new Dictionary<int, int> { [(int)EventFeature.Locations] = (int)AccessRight.ReadWrite });

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(NodeReadActions))]
        [MemberData(nameof(NodeWriteActions))]
        public async Task NodeAction_NoUser_Gets401AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, new Dictionary<int, int> { [(int)EventFeature.Locations] = (int)AccessRight.ReadWrite }, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(12)]
        public async Task NodeAction_UnknownNode_IsRefusedWithoutTheActionRunning(int node)
        {
            var (ran, refusal, asked) = await Run(nameof(SupportDataController.GetSupportData), node, new Dictionary<int, int> { [(int)EventFeature.Locations] = (int)AccessRight.ReadWrite });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Empty(asked);
        }

        [Theory]
        [MemberData(nameof(GlobalActions))]
        public async Task GlobalAction_DenyRole_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, []);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [InlineData(nameof(SupportDataController.GetCountries), (int)EventFeature.Countries)]
        [InlineData(nameof(SupportDataController.GetStates), (int)EventFeature.States)]
        public async Task GlobalAction_ReadOnlyRole_RunsAndChecksItsOwnFeature(string action, int feature)
        {
            var (ran, refusal, asked) = await Run(action, 1, new Dictionary<int, int> { [feature] = (int)AccessRight.ReadOnly });

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal([feature], asked);
        }

        [Theory]
        [MemberData(nameof(GlobalActions))]
        public async Task GlobalAction_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, 1, new Dictionary<int, int> { [(int)EventFeature.Countries] = (int)AccessRight.ReadWrite, [(int)EventFeature.States] = (int)AccessRight.ReadWrite }, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void SupportDataController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(SupportDataController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_nodeReadActions.Concat(_nodeWriteActions).Concat(_globalActions).Order(), actions.Order());
        }

        [Fact]
        public void SupportDataController_NoActionIsAnonymous()
        {
            foreach (string action in _nodeReadActions.Concat(_nodeWriteActions).Concat(_globalActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(SupportDataController), action));
            }

            Assert.Null(typeof(SupportDataController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(SupportDataController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
