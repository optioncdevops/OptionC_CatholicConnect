namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Newsletter page at the filter level: the real FeatureAccessFilter runs against the attributes of the real NewsletterController
    /// actions with an access check that answers per feature (the fake of ChurchEventAccessTests). A read right on Newsletter opens every read action, Read/Write every action;
    /// Read Only never opens a change action; a right on another feature (Announcements, News, Events) opens nothing; no action is anonymous.
    /// </summary>
    public class NewsletterAccessTests
    {
        private static readonly string[] _reads = [nameof(NewsletterController.GetNewsletterList), nameof(NewsletterController.GetNewsletterById), nameof(NewsletterController.GetNewsletterOptions), nameof(NewsletterController.GetCover), nameof(NewsletterController.GetIssueFile)];

        private static readonly string[] _writes = [nameof(NewsletterController.SaveNewsletter), nameof(NewsletterController.UpdateNewsletter), nameof(NewsletterController.SetCurrentNewsletter), nameof(NewsletterController.DeleteNewsletter), nameof(NewsletterController.UploadCover), nameof(NewsletterController.RemoveCover), nameof(NewsletterController.UploadIssueFile), nameof(NewsletterController.DeleteIssueFile)];

        /// <summary>Gets every read action.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets every change action.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _writes];

        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnly_RunsAfterOneCheckOfNewsletter(string action)
        {
            var rights = new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Newsletter] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(NewsletterController), action);

            Assert.True(ran);
            Assert.Equal([(DioceseFeature.Newsletter, false)], rights.Checks);
        }

        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnly_IsRefused(string action)
        {
            var rights = new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Newsletter] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(NewsletterController), action);

            Assert.False(ran);
            Assert.Equal([(DioceseFeature.Newsletter, true)], rights.Checks);
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadWrite_Runs(string action)
        {
            Assert.True(await FeatureAccessHarness.RunAsync(new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Newsletter] = AccessRight.ReadWrite }, typeof(NewsletterController), action));
        }

        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_IsRefused(string action)
        {
            var rights = new ChurchEventAccessTests.FakeFeatureRights { [DioceseFeature.Announcements] = AccessRight.ReadWrite, [DioceseFeature.News] = AccessRight.ReadWrite, [DioceseFeature.Events] = AccessRight.ReadWrite };

            Assert.False(await FeatureAccessHarness.RunAsync(rights, typeof(NewsletterController), action));
            Assert.All(rights.Checks, check => Assert.Equal(DioceseFeature.Newsletter, check.Feature));
        }

        [Fact]
        public void NewsletterController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(NewsletterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            Assert.Null(typeof(NewsletterController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(NewsletterController).GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in _reads)
            {
                Assert.NotNull(typeof(NewsletterController).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            foreach (string action in _writes)
            {
                Assert.Null(typeof(NewsletterController).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }
        }
    }
}
