namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the minutes of meeting at the filter level. A meeting is guarded by the right on the feature of its MINISTRY, so each of the four meeting controllers must make
    /// the real FeatureAccessFilter ask for its own ministry's feature (council 19, commission 20, association 21, community 22), with write required exactly for the actions that change data
    /// (an attachment upload and removal included, a download is a read), and must stop the action when the check refuses. No meeting action is anonymous.
    /// </summary>
    public class MeetingAccessTests
    {
        private static readonly string[] _readActions = [nameof(MeetingControllerBase.GetMeetings), nameof(MeetingControllerBase.GetMeeting), nameof(MeetingControllerBase.GetMeetingOptions), nameof(MeetingControllerBase.GetMeetingAttachment)];
        private static readonly string[] _writeActions = [nameof(MeetingControllerBase.SaveMeeting), nameof(MeetingControllerBase.UpdateMeeting), nameof(MeetingControllerBase.DeleteMeeting), nameof(MeetingControllerBase.SaveMeetingAttachment), nameof(MeetingControllerBase.DeleteMeetingAttachment)];
        private static readonly (Type Controller, DioceseFeature Feature)[] _controllers =
        [
            (typeof(AssociationMeetingController), DioceseFeature.Associations),
            (typeof(CouncilMeetingController), DioceseFeature.Council),
            (typeof(CommissionMeetingController), DioceseFeature.Commissions),
            (typeof(CommunityMeetingController), DioceseFeature.Communities)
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
        public async Task ReadAction_AsksForTheMinistrysFeatureWithoutWrite(string controller, string action)
        {
            var (type, feature) = Find(controller);

            bool ran = await FeatureAccessHarness.RunAsync(_service, type, action);

            Assert.True(ran);
            Assert.Equal((feature, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteCases))]
        public async Task WriteAction_AsksForTheMinistrysFeatureWithWrite(string controller, string action)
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
        public void EveryMinistryHasItsOwnFeature_AndTheFeaturesAreDistinct()
        {
            Assert.Equal(4, _controllers.Select(controller => controller.Feature).Distinct().Count());
            Assert.Equal([19, 20, 21, 22], _controllers.Select(controller => (int)controller.Feature).Order());
        }

        [Fact]
        public void EveryActionOfTheBaseIsCovered_AndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(MeetingControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
            foreach (var controller in _controllers)
            {
                Assert.Null(controller.Controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.NotNull(controller.Controller.GetCustomAttribute<AuthorizeAttribute>());
            }
        }
    }
}
