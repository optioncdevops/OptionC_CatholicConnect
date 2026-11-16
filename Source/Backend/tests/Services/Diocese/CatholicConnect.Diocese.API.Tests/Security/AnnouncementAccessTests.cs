namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Announcements page at the filter level: the real FeatureAccessFilter runs against the attributes of the real AnnouncementController actions and must ask
    /// the access check for the Announcements feature, with write required exactly for the actions that change data, and must stop the action when the check refuses.
    /// </summary>
    public class AnnouncementAccessTests
    {
        private static readonly string[] _readActions = [nameof(AnnouncementController.GetAnnouncements), nameof(AnnouncementController.GetAnnouncement), nameof(AnnouncementController.GetAnnouncementOptions)];
        private static readonly string[] _writeActions = [nameof(AnnouncementController.SaveAnnouncement), nameof(AnnouncementController.UpdateAnnouncement), nameof(AnnouncementController.DeleteAnnouncement)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the AnnouncementController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the AnnouncementController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForTheAnnouncementsFeatureWithoutWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(AnnouncementController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Announcements, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheAnnouncementsFeatureWithWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(AnnouncementController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Announcements, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(AnnouncementController), action);

            Assert.False(ran);
        }

        [Fact]
        public void AnnouncementController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(AnnouncementController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
            Assert.Null(typeof(AnnouncementController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(AnnouncementController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
