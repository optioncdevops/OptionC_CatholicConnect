namespace CatholicConnect.Diocese.API.Tests.Controllers.CongregationReport
{
    /// <summary>
    /// Tests for <see cref="CongregationReportController"/> (Religious Congregations RC9): a staff token is required (no Congregation scheme), every action is a GET guarded by
    /// feature 37 Congregation Report (the Institute Report's id, like the other reports guarded per action), calls its service method once with the bound query and maps the status.
    /// </summary>
    public class CongregationReportControllerTests
    {
        private readonly FakeCongregationReportService _service = new();

        /// <summary>Gets every report action with the service method it calls.</summary>
        public static TheoryData<string, string> Actions { get; } = new()
        {
            { nameof(CongregationReportController.GetSummary), nameof(ICongregationReportService.GetSummaryListAsync) },
            { nameof(CongregationReportController.GetAwayMembers), nameof(ICongregationReportService.GetAwayMemberListAsync) },
            { nameof(CongregationReportController.GetAssignmentsEnding), nameof(ICongregationReportService.GetAssignmentEndingListAsync) },
            { nameof(CongregationReportController.GetHouses), nameof(ICongregationReportService.GetHouseListAsync) },
            { nameof(CongregationReportController.GetWorks), nameof(ICongregationReportService.GetWorkListAsync) }
        };

        [Fact]
        public void Class_RequiresAStaffTokenAndAnActionLevelFeature()
        {
            var authorize = typeof(CongregationReportController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Null(authorize.AuthenticationSchemes);
            Assert.Null(typeof(CongregationReportController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(typeof(CongregationReportController).GetCustomAttribute<CongregationAccessAttribute>());
            Assert.Equal(37, (int)DioceseFeature.CongregationReport);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Action_IsAGetOfFeature37WithAQueryFromTheQueryString(string action, string serviceMethod)
        {
            var method = typeof(CongregationReportController).GetMethod(action)!;

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CongregationReportController), action));
            Assert.Equal(DioceseFeature.CongregationReport, method.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.NotNull(method.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.False(string.IsNullOrEmpty(serviceMethod));
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheFiveReports()
        {
            string[] actions = [.. typeof(CongregationReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            string[] expected =
            [
                nameof(CongregationReportController.GetSummary), nameof(CongregationReportController.GetAwayMembers), nameof(CongregationReportController.GetAssignmentsEnding),
                nameof(CongregationReportController.GetHouses), nameof(CongregationReportController.GetWorks)
            ];

            Assert.Equal(expected.Order(), actions.Order());
        }

        [Fact]
        public void Queries_CarryNoScopeOrAuditColumn()
        {
            foreach (var type in new[] { typeof(CongregationSummaryQueryDTO), typeof(CongregationAwayQueryDTO), typeof(CongregationAssignmentEndingQueryDTO), typeof(CongregationPlaceQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CongregationId", names);
                Assert.DoesNotContain("ProvinceId", names);
                Assert.DoesNotContain("HouseId", names);
                Assert.DoesNotContain("CreatedBy", names);
            }
        }

        [Fact]
        public async Task EveryAction_CallsItsServiceMethodOnceWithTheQuery()
        {
            var controller = new CongregationReportController(_service);
            var summary = new CongregationSummaryQueryDTO { CongregationType = 1, Status = 1 };
            var away = new CongregationAwayQueryDTO { Status = 2, IsAbroad = true };
            var ending = new CongregationAssignmentEndingQueryDTO { Days = 60, Status = 1 };
            var houses = new CongregationPlaceQueryDTO { IsActive = true };
            var works = new CongregationPlaceQueryDTO { PresenceId = 4 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetSummary(summary)));
            Assert.Same(summary, _service.LastArgument);
            await controller.GetAwayMembers(away);
            Assert.Same(away, _service.LastArgument);
            await controller.GetAssignmentsEnding(ending);
            Assert.Same(ending, _service.LastArgument);
            await controller.GetHouses(houses);
            Assert.Same(houses, _service.LastArgument);
            await controller.GetWorks(works);
            Assert.Same(works, _service.LastArgument);

            Assert.Equal(
            [
                nameof(ICongregationReportService.GetSummaryListAsync), nameof(ICongregationReportService.GetAwayMemberListAsync), nameof(ICongregationReportService.GetAssignmentEndingListAsync),
                nameof(ICongregationReportService.GetHouseListAsync), nameof(ICongregationReportService.GetWorkListAsync)
            ], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetSummary_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new CongregationReportController(_service).GetSummary(new CongregationSummaryQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
