namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Circulars page at the filter level: the real FeatureAccessFilter runs against the attributes of the real CircularController
    /// actions with an access check that answers per feature (the fake of ChurchEventAccessTests). A read right on Circulars opens every read action (the report is then
    /// refused by the service for Read Only), Read/Write every action; Read Only never opens a change action; a right on another feature (Announcements, News, Events,
    /// Newsletter) opens nothing; no action is anonymous.
    /// </summary>
    public class CircularAccessTests
    {
        private static readonly string[] _reads = [nameof(CircularController.GetCircularList), nameof(CircularController.GetCircularById), nameof(CircularController.GetCircularOptions), nameof(CircularController.GetSupersedeOptions), nameof(CircularController.GetCircularFile), nameof(CircularController.GetAttachment), nameof(CircularController.GetAcknowledgmentReport)];

        private static readonly string[] _writes = [nameof(CircularController.SaveCircular), nameof(CircularController.UpdateCircular), nameof(CircularController.SetCircularStatus), nameof(CircularController.DeleteCircular), nameof(CircularController.UploadCircularFile), nameof(CircularController.DeleteCircularFile), nameof(CircularController.UploadAttachment), nameof(CircularController.DeleteAttachment)];

        /// <summary>Gets every read action.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets every change action.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _writes];

        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnly_RunsAfterOneCheckOfCirculars(string action)
        {
            var rights = new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Circulars] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(CircularController), action);

            Assert.True(ran);
            Assert.Equal([(DioceseFeature.Circulars, false)], rights.Checks);
        }

        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnly_IsRefused(string action)
        {
            var rights = new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Circulars] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(CircularController), action);

            Assert.False(ran);
            Assert.Equal([(DioceseFeature.Circulars, true)], rights.Checks);
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadWrite_Runs(string action)
        {
            Assert.True(await FeatureAccessHarness.RunAsync(new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Circulars] = AccessRight.ReadWrite }, typeof(CircularController), action));
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_IsRefused(string action)
        {
            var rights = new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Announcements] = AccessRight.ReadWrite, [DioceseFeature.News] = AccessRight.ReadWrite, [DioceseFeature.Events] = AccessRight.ReadWrite, [DioceseFeature.Newsletter] = AccessRight.ReadWrite };

            Assert.False(await FeatureAccessHarness.RunAsync(rights, typeof(CircularController), action));
            Assert.All(rights.Checks, check => Assert.Equal(DioceseFeature.Circulars, check.Feature));
        }

        [Fact]
        public void CircularController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(CircularController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            Assert.Null(typeof(CircularController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(CircularController).GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in _reads)
            {
                Assert.NotNull(typeof(CircularController).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            foreach (string action in _writes)
            {
                Assert.Null(typeof(CircularController).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }
        }
    }
}
