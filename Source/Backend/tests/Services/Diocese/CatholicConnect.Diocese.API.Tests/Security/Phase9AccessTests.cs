namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the phase 9 pages at the filter level: the real FeatureAccessFilter runs against the attributes of the real actions of the Dashboard, Report and
    /// CustomReport controllers and must ask the access check for the feature of the action, with write required exactly for the actions that change data (only custom reports), and must stop the
    /// action when the check refuses (403) or the user is anonymous (401); no action is anonymous.
    /// </summary>
    public class Phase9AccessTests
    {
        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the three controllers with its controller type and feature.</summary>
        public static TheoryData<Type, string, DioceseFeature> ReadActions { get; } = new()
        {
            { typeof(DashboardController), nameof(DashboardController.GetDashboard), DioceseFeature.Dashboard },
            { typeof(ReportController), nameof(ReportController.GetDirectoryParishes), DioceseFeature.DirectoryReport },
            { typeof(ReportController), nameof(ReportController.GetDirectoryMissionParishes), DioceseFeature.DirectoryReport },
            { typeof(ReportController), nameof(ReportController.GetDirectoryAssociations), DioceseFeature.DirectoryReport },
            { typeof(ReportController), nameof(ReportController.GetDirectoryCommunities), DioceseFeature.DirectoryReport },
            { typeof(ReportController), nameof(ReportController.GetInstituteReport), DioceseFeature.CongregationReport },
            { typeof(ReportController), nameof(ReportController.GetInstituteMemberReport), DioceseFeature.CongregationReport },
            { typeof(ReportController), nameof(ReportController.GetInstitutionReport), DioceseFeature.CongregationReport },
            { typeof(ReportController), nameof(ReportController.GetPastorTransferReport), DioceseFeature.PastorTransferReport },
            { typeof(ReportController), nameof(ReportController.GetPastorTransferReportOptions), DioceseFeature.PastorTransferReport },
            { typeof(CustomReportController), nameof(CustomReportController.GetCustomReports), DioceseFeature.CustomReport },
            { typeof(CustomReportController), nameof(CustomReportController.GetCustomReport), DioceseFeature.CustomReport },
            { typeof(CustomReportController), nameof(CustomReportController.GetCustomReportColumns), DioceseFeature.CustomReport },
            { typeof(CustomReportController), nameof(CustomReportController.RunCustomReport), DioceseFeature.CustomReport }
        };

        /// <summary>Gets every write action of the custom report controller.</summary>
        public static TheoryData<string> WriteActions { get; } = [nameof(CustomReportController.SaveCustomReport), nameof(CustomReportController.UpdateCustomReport), nameof(CustomReportController.DeleteCustomReport)];

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForItsFeatureWithoutWrite(Type controller, string action, DioceseFeature feature)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, controller, action);

            Assert.True(ran);
            Assert.Equal((feature, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheCustomReportFeatureWithWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(CustomReportController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.CustomReport, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_NoRight_TheActionDoesNotRun(Type controller, string action, DioceseFeature feature)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, controller, action);

            Assert.False(ran);
            Assert.Equal((feature, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyOrNoRight_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(CustomReportController), action);

            Assert.False(ran);
            Assert.Equal((DioceseFeature.CustomReport, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_NoToken_TheActionDoesNotRun(Type controller, string action, DioceseFeature feature)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            bool ran = await FeatureAccessHarness.RunAsync(_service, controller, action);

            Assert.False(ran);
            Assert.Equal((feature, false), _service.LastArgument);
        }

        [Theory]
        [InlineData(typeof(DashboardController))]
        [InlineData(typeof(ReportController))]
        [InlineData(typeof(CustomReportController))]
        public void Controller_RequiresAnAuthenticatedUserAndIsNeverAnonymous(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.All(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
        }

        [Fact]
        public void EveryPublicAction_IsCoveredByTheTables()
        {
            string[] covered =
            [
                nameof(DashboardController.GetDashboard), nameof(ReportController.GetDirectoryParishes), nameof(ReportController.GetDirectoryMissionParishes), nameof(ReportController.GetDirectoryAssociations),
                nameof(ReportController.GetDirectoryCommunities), nameof(ReportController.GetInstituteReport), nameof(ReportController.GetInstituteMemberReport), nameof(ReportController.GetInstitutionReport),
                nameof(ReportController.GetPastorTransferReport), nameof(ReportController.GetPastorTransferReportOptions), nameof(CustomReportController.GetCustomReports),
                nameof(CustomReportController.GetCustomReport), nameof(CustomReportController.GetCustomReportColumns), nameof(CustomReportController.RunCustomReport),
                nameof(CustomReportController.SaveCustomReport), nameof(CustomReportController.UpdateCustomReport), nameof(CustomReportController.DeleteCustomReport)
            ];
            string[] actual =
            [
                .. new[] { typeof(DashboardController), typeof(ReportController), typeof(CustomReportController) }
                    .SelectMany(controller => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name))
            ];

            Assert.Equal(covered.Order(), actual.Order());
        }

        [Fact]
        public void OnlyTheCustomReportControllerChangesData()
        {
            string[] writing =
            [
                .. new[] { typeof(DashboardController), typeof(ReportController) }
                    .SelectMany(controller => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    .Where(method => method.GetCustomAttributes().Any(attribute => attribute is HttpPostAttribute or HttpPutAttribute or HttpDeleteAttribute or HttpPatchAttribute))
                    .Select(method => method.Name)
            ];

            Assert.Empty(writing);
        }
    }
}
