namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the parish half of the Notification page at the filter level: the real FeatureAccessFilter runs against the attributes of the real
    /// ParishNotificationController actions and must ask the access check for the Notification feature, with write required exactly for the actions that change data, and must stop the
    /// action when the check refuses.
    /// </summary>
    public class ParishNotificationAccessTests
    {
        private static readonly string[] _readActions = [nameof(ParishNotificationController.GetParishNotifications), nameof(ParishNotificationController.GetParishNotification), nameof(ParishNotificationController.GetParishNotificationOptions)];
        private static readonly string[] _writeActions = [nameof(ParishNotificationController.SaveParishNotification), nameof(ParishNotificationController.CancelParishNotification)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the ParishNotificationController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the ParishNotificationController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForTheNotificationFeatureWithoutWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ParishNotificationController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Notification, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheNotificationFeatureWithWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ParishNotificationController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Notification, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ParishNotificationController), action);

            Assert.False(ran);
        }

        [Fact]
        public void ParishNotificationController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(ParishNotificationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
            Assert.Null(typeof(ParishNotificationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(ParishNotificationController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
