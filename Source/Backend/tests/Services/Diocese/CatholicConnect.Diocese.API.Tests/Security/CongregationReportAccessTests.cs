namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Security tests of the congregation reports (Religious Congregations RC9): the real FeatureAccessFilter asks for feature 37 (read) on every CongregationReport action and stops it
    /// when the check refuses (403) or the user is anonymous (401); the old Institute Report actions keep the same feature; and the validator chosen for a portal query is the
    /// portal's (which refuses a congregation type), never the Diocese one, because the validation filter resolves IValidator by the exact type of the argument.
    /// </summary>
    public class CongregationReportAccessTests
    {
        private readonly FakeServices _service = new();

        /// <summary>Gets every action of the Congregation Report.</summary>
        public static TheoryData<string> Actions { get; } =
        [
            nameof(CongregationReportController.GetSummary), nameof(CongregationReportController.GetAwayMembers), nameof(CongregationReportController.GetAssignmentsEnding),
            nameof(CongregationReportController.GetHouses), nameof(CongregationReportController.GetWorks)
        ];

        /// <summary>Gets the three Institute Report actions that stay on feature 37, unlinked from the menu.</summary>
        public static TheoryData<string> InstituteActions { get; } = [nameof(ReportController.GetInstituteReport), nameof(ReportController.GetInstituteMemberReport), nameof(ReportController.GetInstitutionReport)];

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_AsksForFeature37WithoutWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(CongregationReportController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.CongregationReport, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_NoRight_DoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(CongregationReportController), action);

            Assert.False(ran);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_NoToken_DoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(CongregationReportController), action);

            Assert.False(ran);
        }

        [Theory]
        [MemberData(nameof(InstituteActions))]
        public async Task InstituteReportAction_StaysOnFeature37(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ReportController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.CongregationReport, false), _service.LastArgument);
        }

        [Fact]
        public void Validators_APortalQueryGetsThePortalValidatorAndADioceseQueryTheDioceseOne()
        {
            var services = new ServiceCollection();
            FluentValidation.ServiceCollectionExtensions.AddValidatorsFromAssembly(services, typeof(CongregationReportController).Assembly);
            var provider = services.BuildServiceProvider();

            Assert.IsType<PortalSummaryQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<PortalSummaryQueryDTO>)));
            Assert.IsType<PortalAwayQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<PortalAwayQueryDTO>)));
            Assert.IsType<PortalAssignmentEndingQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<PortalAssignmentEndingQueryDTO>)));
            Assert.IsType<CongregationSummaryQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<CongregationSummaryQueryDTO>)));
            Assert.IsType<CongregationAwayQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<CongregationAwayQueryDTO>)));
            Assert.IsType<CongregationAssignmentEndingQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<CongregationAssignmentEndingQueryDTO>)));
            Assert.IsType<CongregationPlaceQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<CongregationPlaceQueryDTO>)));
        }
    }
}
