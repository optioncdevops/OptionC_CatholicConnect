namespace CatholicConnect.Diocese.API.Tests.Controllers.CongregationPortal
{
    /// <summary>
    /// Tests for <see cref="PortalReportController"/> (Congregation portal, Religious Congregations RC9): the class names the Congregation scheme only, carries the fresh account
    /// check for any role (a Local Superior may read the reports of the house), names no staff feature, every action is a GET with its query from the query string, the portal
    /// queries carry no scope, and each action calls its service method once and maps the status.
    /// </summary>
    public class PortalReportControllerTests
    {
        private readonly FakePortalReportService _service = new();

        [Fact]
        public void Class_NamesTheCongregationSchemeAndTheAccessCheckForAnyRole()
        {
            var type = typeof(PortalReportController);

            Assert.Equal(CongregationAuthentication.Scheme, type.GetCustomAttribute<AuthorizeAttribute>()!.AuthenticationSchemes);
            Assert.Null(type.GetCustomAttribute<CongregationAccessAttribute>()!.Role);
            Assert.Null(type.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(type.GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Actions_AreThreeGetsWithTheirQueryFromTheQueryString()
        {
            var type = typeof(PortalReportController);
            string[] actions = [.. type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            string[] expected = [nameof(PortalReportController.GetAssignmentsEnding), nameof(PortalReportController.GetAwayMembers), nameof(PortalReportController.GetSummary)];
            Assert.Equal(expected, actions.Order());
            foreach (string action in actions)
            {
                var method = type.GetMethod(action)!;
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
                Assert.NotNull(method.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            }
        }

        [Fact]
        public void Queries_CarryNoScopeOrAuditColumn()
        {
            foreach (var type in new[] { typeof(PortalSummaryQueryDTO), typeof(PortalAwayQueryDTO), typeof(PortalAssignmentEndingQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CongregationId", names);
                Assert.DoesNotContain("ProvinceId", names);
                Assert.DoesNotContain("HouseId", names);
                Assert.DoesNotContain("PortalRole", names);
                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CreatedBy", names);
            }
        }

        [Fact]
        public async Task EveryAction_CallsItsServiceMethodOnceWithTheQuery()
        {
            var controller = new PortalReportController(_service);
            var summary = new PortalSummaryQueryDTO { PresenceId = 3 };
            var away = new PortalAwayQueryDTO { Status = 2 };
            var ending = new PortalAssignmentEndingQueryDTO { Days = 90 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetSummary(summary)));
            Assert.Same(summary, _service.LastArgument);
            await controller.GetAwayMembers(away);
            Assert.Same(away, _service.LastArgument);
            await controller.GetAssignmentsEnding(ending);
            Assert.Same(ending, _service.LastArgument);

            Assert.Equal([nameof(IPortalReportService.GetSummaryListAsync), nameof(IPortalReportService.GetAwayMemberListAsync), nameof(IPortalReportService.GetAssignmentEndingListAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetAwayMembers_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new PortalReportController(_service).GetAwayMembers(new PortalAwayQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
