namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the phase 7 (step B) controllers: the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real BaseCommunityController (Base Community, feature 44) and ParishProgramController (Programs, feature 106) actions. Each controller checks
    /// its own menu feature: Read Only reads, only Read/Write writes, a right on another feature only is refused, no user is refused.
    /// </summary>
    public class BaseCommunityAccessTests
    {
        private static readonly (Type Controller, string Action)[] _reads =
        [
            (typeof(BaseCommunityController), nameof(BaseCommunityController.GetBaseCommunities)),
            (typeof(BaseCommunityController), nameof(BaseCommunityController.GetBaseCommunity)),
            (typeof(BaseCommunityController), nameof(BaseCommunityController.GetBaseCommunityFamilies)),
            (typeof(BaseCommunityController), nameof(BaseCommunityController.GetBaseCommunityMembers)),
            (typeof(BaseCommunityController), nameof(BaseCommunityController.GetBaseCommunityPresidents)),
            (typeof(ParishProgramController), nameof(ParishProgramController.GetPrograms)),
            (typeof(ParishProgramController), nameof(ParishProgramController.GetProgram))
        ];

        private static readonly (Type Controller, string Action)[] _writes =
        [
            (typeof(BaseCommunityController), nameof(BaseCommunityController.SaveBaseCommunity)),
            (typeof(BaseCommunityController), nameof(BaseCommunityController.UpdateBaseCommunity)),
            (typeof(BaseCommunityController), nameof(BaseCommunityController.DeleteBaseCommunity)),
            (typeof(ParishProgramController), nameof(ParishProgramController.SaveProgram)),
            (typeof(ParishProgramController), nameof(ParishProgramController.UpdateProgram)),
            (typeof(ParishProgramController), nameof(ParishProgramController.DeleteProgram))
        ];

        private static readonly Dictionary<string, (Type Controller, ParishFeature Feature)> _controllers = new()
        {
            [nameof(BaseCommunityController)] = (typeof(BaseCommunityController), ParishFeature.BaseCommunities),
            [nameof(ParishProgramController)] = (typeof(ParishProgramController), ParishFeature.Programs)
        };

        /// <summary>Gets every read action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = Data(_reads);

        /// <summary>Gets every write action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Data(_writes);

        /// <summary>Gets every action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = Data([.. _reads, .. _writes]);

        private static TheoryData<string, ParishFeature, string> Data((Type Controller, string Action)[] actions)
        {
            var data = new TheoryData<string, ParishFeature, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller.Name, _controllers[controller.Name].Feature, action);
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
            var other = feature == ParishFeature.BaseCommunities ? ParishFeature.Programs : ParishFeature.BaseCommunities;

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

        [Theory]
        [InlineData(nameof(BaseCommunityController))]
        [InlineData(nameof(ParishProgramController))]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous(string controllerName)
        {
            var controller = _controllers[controllerName].Controller;
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] covered = [.. _reads.Concat(_writes).Where(item => item.Controller == controller).Select(item => item.Action)];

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
