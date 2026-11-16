namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the ministry controllers: the real FeatureAccessFilter and AuthenticationService run against the attributes of
    /// CouncilController, AssociationController and CommunityController with the actions inherited from MinistryControllerBase. Each controller checks its own
    /// menu feature (40, 42, 43): Read Only reads, only Read/Write writes, another ministry kind's right is refused, no user is refused.
    /// </summary>
    public class MinistryAccessTests
    {
        private static readonly string[] _reads =
        [
            nameof(MinistryControllerBase.GetMinistries), nameof(MinistryControllerBase.GetMinistry), nameof(MinistryControllerBase.GetMinistryOptions),
            nameof(MinistryControllerBase.GetMinistryMembers), nameof(MinistryControllerBase.GetMinistryMember), nameof(MinistryControllerBase.SearchMinistryPeople)
        ];

        private static readonly string[] _writes =
        [
            nameof(MinistryControllerBase.SaveMinistry), nameof(MinistryControllerBase.SaveMinistryMember), nameof(MinistryControllerBase.UpdateMinistry),
            nameof(MinistryControllerBase.UpdateMinistryMember), nameof(MinistryControllerBase.DeleteMinistry), nameof(MinistryControllerBase.DeleteMinistryMember)
        ];

        private static readonly Dictionary<string, (Type Controller, ParishFeature Feature)> _controllers = new()
        {
            [nameof(CouncilController)] = (typeof(CouncilController), ParishFeature.Councils),
            [nameof(AssociationController)] = (typeof(AssociationController), ParishFeature.Associations),
            [nameof(CommunityController)] = (typeof(CommunityController), ParishFeature.Communities)
        };

        /// <summary>Gets every read action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = Cross(_reads);

        /// <summary>Gets every write action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Cross(_writes);

        /// <summary>Gets every action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = Cross([.. _reads, .. _writes]);

        private static TheoryData<string, ParishFeature, string> Cross(string[] actions)
        {
            var data = new TheoryData<string, ParishFeature, string>();
            foreach (var entry in _controllers)
            {
                foreach (string action in actions)
                {
                    data.Add(entry.Key, entry.Value.Feature, action);
                }
            }

            return data;
        }

        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string controllerName, string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = _controllers[controllerName].Controller;
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnlyOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnlyOnItsFeature_Gets403(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadWriteOnItsFeature_Runs(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherMinistryKindOnly_Gets403(string controller, ParishFeature feature, string action)
        {
            var other = feature == ParishFeature.Councils ? ParishFeature.Associations : ParishFeature.Councils;

            var (ran, refusal, _) = await Run(controller, action, other, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void Base_EveryPublicActionIsCovered()
        {
            string[] actions = [.. typeof(MinistryControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            foreach (var entry in _controllers.Values)
            {
                Assert.Empty(entry.Controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            }
        }
    }
}
