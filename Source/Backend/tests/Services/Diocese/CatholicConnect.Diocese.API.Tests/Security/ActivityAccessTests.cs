namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the activities at the filter level. An activity is guarded by the right on the feature of its OWNER, so each of the five activity controllers must make the real
    /// FeatureAccessFilter ask for its own owner's feature (council 19, commission 20, association 21, community 22, program 41), with write required exactly for the actions that change data, and
    /// must stop the action when the check refuses. No activity action is anonymous.
    /// </summary>
    public class ActivityAccessTests
    {
        private static readonly string[] _readActions = [nameof(ActivityControllerBase.GetActivities), nameof(ActivityControllerBase.GetActivity), nameof(ActivityControllerBase.GetActivityOptions)];
        private static readonly string[] _writeActions = [nameof(ActivityControllerBase.SaveActivity), nameof(ActivityControllerBase.UpdateActivity), nameof(ActivityControllerBase.DeleteActivity)];
        private static readonly (Type Controller, DioceseFeature Feature)[] _controllers =
        [
            (typeof(AssociationActivityController), DioceseFeature.Associations),
            (typeof(CouncilActivityController), DioceseFeature.Council),
            (typeof(CommissionActivityController), DioceseFeature.Commissions),
            (typeof(CommunityActivityController), DioceseFeature.Communities),
            (typeof(ProgramActivityController), DioceseFeature.Programs)
        ];

        private readonly FakeServices _service = new();

        /// <summary>Gets every (controller, read action) pair.</summary>
        public static TheoryData<string, string> ReadCases { get; } = Cases(_readActions);

        /// <summary>Gets every (controller, write action) pair.</summary>
        public static TheoryData<string, string> WriteCases { get; } = Cases(_writeActions);

        private static TheoryData<string, string> Cases(string[] actions)
        {
            var data = new TheoryData<string, string>();
            foreach (var controller in _controllers)
            {
                foreach (string action in actions)
                {
                    data.Add(controller.Controller.Name, action);
                }
            }

            return data;
        }

        private static (Type Controller, DioceseFeature Feature) Find(string name)
        {
            return _controllers.Single(controller => controller.Controller.Name == name);
        }

        [Theory]
        [MemberData(nameof(ReadCases))]
        public async Task ReadAction_AsksForTheOwnersFeatureWithoutWrite(string controller, string action)
        {
            var (type, feature) = Find(controller);

            bool ran = await FeatureAccessHarness.RunAsync(_service, type, action);

            Assert.True(ran);
            Assert.Equal((feature, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteCases))]
        public async Task WriteAction_AsksForTheOwnersFeatureWithWrite(string controller, string action)
        {
            var (type, feature) = Find(controller);

            bool ran = await FeatureAccessHarness.RunAsync(_service, type, action);

            Assert.True(ran);
            Assert.Equal((feature, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadCases))]
        [MemberData(nameof(WriteCases))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string controller, string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, Find(controller).Controller, action);

            Assert.False(ran);
        }

        [Fact]
        public void EveryOwnerHasItsOwnFeature_AndTheFeaturesAreDistinct()
        {
            Assert.Equal(5, _controllers.Select(controller => controller.Feature).Distinct().Count());
            Assert.Equal([19, 20, 21, 22, 41], _controllers.Select(controller => (int)controller.Feature).Order());
        }

        [Fact]
        public void EveryActionOfTheBaseIsCovered_AndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(ActivityControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
            foreach (var controller in _controllers)
            {
                Assert.Null(controller.Controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.NotNull(controller.Controller.GetCustomAttribute<AuthorizeAttribute>());
            }
        }
    }
}
