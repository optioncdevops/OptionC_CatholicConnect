namespace CatholicConnect.Diocese.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="ReportController"/>: a token is required, every action is a GET with the feature of its report (Directory 32, Institute Report 37, Pastor Transfer 44), calls its service
    /// method once with the bound query and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ReportControllerTests
    {
        private readonly FakeReportService _service = new();

        /// <summary>Gets every report action with its feature and the service method it calls.</summary>
        public static TheoryData<string, DioceseFeature, string> Actions { get; } = new()
        {
            { nameof(ReportController.GetDirectoryParishes), DioceseFeature.DirectoryReport, nameof(IReportService.GetDirectoryParishListAsync) },
            { nameof(ReportController.GetDirectoryMissionParishes), DioceseFeature.DirectoryReport, nameof(IReportService.GetDirectoryMissionParishListAsync) },
            { nameof(ReportController.GetDirectoryAssociations), DioceseFeature.DirectoryReport, nameof(IReportService.GetDirectoryAssociationListAsync) },
            { nameof(ReportController.GetDirectoryCommunities), DioceseFeature.DirectoryReport, nameof(IReportService.GetDirectoryCommunityListAsync) },
            { nameof(ReportController.GetInstituteReport), DioceseFeature.CongregationReport, nameof(IReportService.GetInstituteReportListAsync) },
            { nameof(ReportController.GetInstituteMemberReport), DioceseFeature.CongregationReport, nameof(IReportService.GetInstituteMemberReportListAsync) },
            { nameof(ReportController.GetInstitutionReport), DioceseFeature.CongregationReport, nameof(IReportService.GetInstitutionReportListAsync) },
            { nameof(ReportController.GetPastorTransferReport), DioceseFeature.PastorTransferReport, nameof(IReportService.GetPastorTransferReportListAsync) },
            { nameof(ReportController.GetPastorTransferReportOptions), DioceseFeature.PastorTransferReport, nameof(IReportService.GetPastorTransferReportOptionsAsync) }
        };

        [Fact]
        public void Class_RequiresATokenAndAnActionLevelFeature()
        {
            Assert.NotNull(typeof(ReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ReportController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(32, (int)DioceseFeature.DirectoryReport);
            Assert.Equal(37, (int)DioceseFeature.CongregationReport);
            Assert.Equal(44, (int)DioceseFeature.PastorTransferReport);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Action_IsAGetWithItsReportFeature(string action, DioceseFeature feature, string serviceMethod)
        {
            var method = typeof(ReportController).GetMethod(action)!;

            Assert.Contains(method.GetCustomAttributes(), attribute => attribute is HttpGetAttribute);
            Assert.Equal(feature, method.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(string.IsNullOrEmpty(serviceMethod));
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheNineReportActions()
        {
            string[] actions = [.. typeof(ReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            string[] expected =
            [
                nameof(ReportController.GetDirectoryParishes), nameof(ReportController.GetDirectoryMissionParishes), nameof(ReportController.GetDirectoryAssociations), nameof(ReportController.GetDirectoryCommunities),
                nameof(ReportController.GetInstituteReport), nameof(ReportController.GetInstituteMemberReport), nameof(ReportController.GetInstitutionReport), nameof(ReportController.GetPastorTransferReport),
                nameof(ReportController.GetPastorTransferReportOptions)
            ];

            Assert.Equal(expected.Order(), actions.Order());
        }

        [Fact]
        public async Task GetDirectoryParishes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ReportQueryDTO { PageNumber = 2, PageSize = 50, Search = "St", SortBy = "city" };

            var result = await new ReportController(_service).GetDirectoryParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IReportService.GetDirectoryParishListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task EveryReportAction_CallsItsServiceMethodOnceWithTheQuery()
        {
            var plain = new ReportQueryDTO();
            var members = new InstituteMemberReportQueryDTO { InstituteId = 3 };
            var transfers = new PastorTransferReportQueryDTO { ParishId = 2 };
            var controller = new ReportController(_service);

            await controller.GetDirectoryMissionParishes(plain);
            await controller.GetDirectoryAssociations(plain);
            await controller.GetDirectoryCommunities(plain);
            await controller.GetInstituteReport(plain);
            await controller.GetInstituteMemberReport(members);
            await controller.GetInstitutionReport(plain);
            await controller.GetPastorTransferReport(transfers);
            await controller.GetPastorTransferReportOptions();

            Assert.Equal(
            [
                nameof(IReportService.GetDirectoryMissionParishListAsync), nameof(IReportService.GetDirectoryAssociationListAsync), nameof(IReportService.GetDirectoryCommunityListAsync),
                nameof(IReportService.GetInstituteReportListAsync), nameof(IReportService.GetInstituteMemberReportListAsync), nameof(IReportService.GetInstitutionReportListAsync),
                nameof(IReportService.GetPastorTransferReportListAsync), nameof(IReportService.GetPastorTransferReportOptionsAsync)
            ], _service.Calls);
        }

        [Fact]
        public async Task GetPastorTransferReport_PassesTheBoundFiltersOn()
        {
            var query = new PastorTransferReportQueryDTO { ParishId = 4, FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) };

            await new ReportController(_service).GetPastorTransferReport(query);

            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDirectoryParishes_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new ReportController(_service).GetDirectoryParishes(new ReportQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
