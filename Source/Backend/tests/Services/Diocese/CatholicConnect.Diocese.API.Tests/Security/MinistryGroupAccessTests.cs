namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Groups pages at the filter level: the real FeatureAccessFilter runs against the attributes of the real MinistryGroupController actions and must ask the
    /// access check for the Groups feature without write (every action is a read), and must stop the action when the check refuses. No action is anonymous.
    /// </summary>
    public class MinistryGroupAccessTests
    {
        private static readonly string[] _readActions = [nameof(MinistryGroupController.GetMyGroups), nameof(MinistryGroupController.GetGroup), nameof(MinistryGroupController.GetGroupMembers), nameof(MinistryGroupController.GetGroupActivities), nameof(MinistryGroupController.GetGroupMeetings)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every action of the MinistryGroupController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task Action_AsksForTheGroupsFeatureWithoutWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(MinistryGroupController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Groups, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(MinistryGroupController), action);

            Assert.False(ran);
        }

        [Fact]
        public void MinistryGroupController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(MinistryGroupController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Order(), actions.Order());
            Assert.Null(typeof(MinistryGroupController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(MinistryGroupController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
