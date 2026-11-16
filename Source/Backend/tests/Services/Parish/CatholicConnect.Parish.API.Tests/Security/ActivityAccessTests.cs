namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the activity controllers: the real FeatureAccessFilter and AuthenticationService run against the attributes of
    /// ActivityController, CouncilActivityController, AssociationActivityController, CommunityActivityController, BaseCommunityActivityController and
    /// ProgramActivityController with the actions inherited from ActivityControllerBase (and the calendar of ActivityController). Each controller checks the menu
    /// feature of its parent page (98, 40, 42, 43, 44, 106): Read Only reads, only Read/Write writes, another feature's right is refused, no user is refused.
    /// </summary>
    public class ActivityAccessTests
    {
        private static readonly string[] _reads =
        [
            nameof(ActivityControllerBase.GetActivities), nameof(ActivityControllerBase.GetActivity), nameof(ActivityControllerBase.GetActivityOptions)
        ];

        private static readonly string[] _writes =
        [
            nameof(ActivityControllerBase.SaveActivity), nameof(ActivityControllerBase.UpdateActivity), nameof(ActivityControllerBase.DeleteActivity)
        ];

        private static readonly Dictionary<string, (Type Controller, ParishFeature Feature)> _controllers = new()
        {
            [nameof(ActivityController)] = (typeof(ActivityController), ParishFeature.Activities),
            [nameof(CouncilActivityController)] = (typeof(CouncilActivityController), ParishFeature.Councils),
            [nameof(AssociationActivityController)] = (typeof(AssociationActivityController), ParishFeature.Associations),
            [nameof(CommunityActivityController)] = (typeof(CommunityActivityController), ParishFeature.Communities),
            [nameof(BaseCommunityActivityController)] = (typeof(BaseCommunityActivityController), ParishFeature.BaseCommunities),
            [nameof(ProgramActivityController)] = (typeof(ProgramActivityController), ParishFeature.Programs)
        };

        /// <summary>Gets every read action of every controller with its feature, and the calendar of ActivityController.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = WithCalendar(Cross(_reads));

        /// <summary>Gets every write action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Cross(_writes);

        /// <summary>Gets every action of every controller with its feature, and the calendar of ActivityController.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = WithCalendar(Cross([.. _reads, .. _writes]));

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

        private static TheoryData<string, ParishFeature, string> WithCalendar(TheoryData<string, ParishFeature, string> data)
        {
            data.Add(nameof(ActivityController), ParishFeature.Activities, nameof(ActivityController.GetActivityCalendar));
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
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadWriteOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(string controller, ParishFeature feature, string action)
        {
            var other = feature == ParishFeature.Activities ? ParishFeature.Councils : ParishFeature.Activities;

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
            string[] actions = [.. typeof(ActivityControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            foreach (var entry in _controllers.Where(entry => entry.Key != nameof(ActivityController)))
            {
                Assert.Empty(entry.Value.Controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            }

            string[] own = [.. typeof(ActivityController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            Assert.Equal([nameof(ActivityController.GetActivityCalendar)], own);
        }
    }
}
