namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Events page at the filter level: the real FeatureAccessFilter runs against the attributes of the real ChurchEventController
    /// actions with an access check that answers per feature. A read right on Events opens every read action, Read/Write every action; a read right on Diocese Calendar
    /// (feature 40) alone opens exactly GetEventCalendar, GetEventOptions, GetEventById, GetBanner and GetFile and no list or change action; Read/Write on Diocese Calendar
    /// never opens a change action; a sign-in failure (401) or an error (500) never falls back to the second feature.
    /// </summary>
    public class ChurchEventAccessTests
    {
        private static readonly string[] _calendarActions = [nameof(ChurchEventController.GetEventCalendar), nameof(ChurchEventController.GetEventOptions), nameof(ChurchEventController.GetEventById), nameof(ChurchEventController.GetBanner), nameof(ChurchEventController.GetFile)];
        private static readonly string[] _writeActions = [nameof(ChurchEventController.SaveEvent), nameof(ChurchEventController.UpdateEvent), nameof(ChurchEventController.DeleteEvent), nameof(ChurchEventController.UploadBanner), nameof(ChurchEventController.RemoveBanner), nameof(ChurchEventController.UploadFile), nameof(ChurchEventController.DeleteFile)];

        /// <summary>Gets the read actions the Diocese Calendar right also opens.</summary>
        public static TheoryData<string> CalendarActions { get; } = [.. _calendarActions];

        /// <summary>Gets every change action.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> AllActions { get; } = [.. _calendarActions, nameof(ChurchEventController.GetEventList), .. _writeActions];

        [Theory]
        [MemberData(nameof(CalendarActions))]
        public async Task CalendarReadAction_DioceseCalendarReadOnlyWithoutEvents_Runs(string action)
        {
            var rights = new FakeFeatureRights { [DioceseFeature.DioceseCalendar] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(ChurchEventController), action);

            Assert.True(ran);
            Assert.Equal([(DioceseFeature.Events, false), (DioceseFeature.DioceseCalendar, false)], rights.Checks);
        }

        [Fact]
        public async Task EventList_DioceseCalendarRightOnly_IsRefused()
        {
            var rights = new FakeFeatureRights { [DioceseFeature.DioceseCalendar] = AccessRight.ReadWrite };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(ChurchEventController), nameof(ChurchEventController.GetEventList));

            Assert.False(ran);
            Assert.Equal([(DioceseFeature.Events, false)], rights.Checks);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_DioceseCalendarReadWriteWithoutEvents_IsRefusedWithoutAFallback(string action)
        {
            var rights = new FakeFeatureRights { [DioceseFeature.DioceseCalendar] = AccessRight.ReadWrite, [DioceseFeature.Events] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(ChurchEventController), action);

            Assert.False(ran);
            Assert.Equal([(DioceseFeature.Events, true)], rights.Checks);
        }

        [Theory]
        [MemberData(nameof(AllActions))]
        public async Task AnyAction_EventsReadWrite_RunsAfterOneCheck(string action)
        {
            var rights = new FakeFeatureRights { [DioceseFeature.Events] = AccessRight.ReadWrite };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(ChurchEventController), action);

            Assert.True(ran);
            Assert.Single(rights.Checks);
            Assert.Equal(DioceseFeature.Events, rights.Checks[0].Feature);
        }

        [Theory]
        [MemberData(nameof(AllActions))]
        public async Task AnyAction_NoRightOnEitherFeature_IsRefused(string action)
        {
            Assert.False(await FeatureAccessHarness.RunAsync(new FakeFeatureRights(), typeof(ChurchEventController), action));
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized)]
        [InlineData(ErrorCodes.InternalServerError)]
        public async Task CalendarReadAction_SignInFailureOrError_NeverFallsBack(int statusCode)
        {
            var rights = new FakeFeatureRights { FixedAnswer = statusCode, [DioceseFeature.DioceseCalendar] = AccessRight.ReadOnly };

            bool ran = await FeatureAccessHarness.RunAsync(rights, typeof(ChurchEventController), nameof(ChurchEventController.GetEventCalendar));

            Assert.False(ran);
            Assert.Single(rights.Checks);
        }

        [Fact]
        public void ChurchEventController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(ChurchEventController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_calendarActions.Append(nameof(ChurchEventController.GetEventList)).Concat(_writeActions).Order(), actions.Order());
            Assert.Null(typeof(ChurchEventController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(ChurchEventController).GetCustomAttribute<AuthorizeAttribute>());
        }

        /// <summary>
        /// A fake IAuthenticationService whose access check answers by feature, as IAuthenticationService.CheckFeatureAccessAsync does from Diocese.ModuleRight: Read/Write
        /// allows everything, Read Only allows a read, no right (or Deny) answers Forbidden; FixedAnswer replaces every answer with that status. Records every check.
        /// </summary>
        public sealed class FakeFeatureRights: Dictionary<DioceseFeature, AccessRight>, IAuthenticationService
        {
            /// <summary>Gets or sets a status code every check answers instead of the rights (UnAuthorized or InternalServerError), or null to use the rights.</summary>
            public int? FixedAnswer { get; set; }

            /// <summary>Gets the checks asked, in order.</summary>
            public List<(DioceseFeature Feature, bool RequiresWrite)> Checks { get; } = [];

            /// <summary>Answers from the rights of the feature.</summary>
            /// <param name="feature">The feature.</param>
            /// <param name="requiresWrite">Whether the action writes.</param>
            /// <returns>Success or Forbidden, or the fixed answer.</returns>
            public Task<ResultArgs> CheckFeatureAccessAsync(DioceseFeature feature, bool requiresWrite)
            {
                Checks.Add((feature, requiresWrite));
                var right = TryGetValue(feature, out var value) ? value : AccessRight.Deny;
                bool allowed = right == AccessRight.ReadWrite || (!requiresWrite && right == AccessRight.ReadOnly);
                int status = FixedAnswer ?? (allowed ? ErrorCodes.Success : ErrorCodes.Forbidden);
                return Task.FromResult(new ResultArgs { StatusCode = status, StatusMessage = status == ErrorCodes.Success ? ErrorMessages.Success : ErrorMessages.Forbidden });
            }

            /// <summary>Not used by the filter.</summary>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> GetSessionAsync()
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the filter.</summary>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> SignOutAsync()
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the filter.</summary>
            /// <param name="input">The sign-in.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> SignInAsync(SignInDTO input)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the filter.</summary>
            /// <param name="input">The role switch.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the filter.</summary>
            /// <param name="input">The password change.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the filter.</summary>
            /// <param name="input">The login transfer.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> ConsumeLoginTransferAsync(ConsumeLoginTransferDTO input)
            {
                throw new NotSupportedException();
            }
        }
    }
}
