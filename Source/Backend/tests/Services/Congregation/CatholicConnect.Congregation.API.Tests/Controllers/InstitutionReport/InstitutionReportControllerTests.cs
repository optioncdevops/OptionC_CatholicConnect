namespace CatholicConnect.Congregation.API.Tests.Controllers.InstitutionReport
{
    /// <summary>
    /// Tests for <see cref="InstitutionReportController"/> of the Congregation API (Institutions phase IN4): a token is required, every action is a GET guarded by feature 8
    /// (controller level), the query carries no scope or audit column (the scope comes from the token), each action calls its service method once and the status is mapped.
    /// </summary>
    public class InstitutionReportControllerTests
    {
        private readonly FakeInstitutionReportService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            var access = typeof(InstitutionReportController).GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(typeof(InstitutionReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(access);
            Assert.Equal(CongregationFeature.Institutions, access.Feature);
            Assert.Equal(8, (int)CongregationFeature.Institutions);
            Assert.Null(typeof(InstitutionReportController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Theory]
        [InlineData(nameof(InstitutionReportController.GetInstitutionReport))]
        [InlineData(nameof(InstitutionReportController.GetInstitutionReportSummary))]
        [InlineData(nameof(InstitutionReportController.GetInstitutionReportOptions))]
        public void EveryAction_IsAGetWithoutAnonymousAccessOrOwnFeature(string action)
        {
            var method = typeof(InstitutionReportController).GetMethod(action)!;

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionReportController), action));
            Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheThreeReads()
        {
            string[] actions = [.. typeof(InstitutionReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            string[] expected = [nameof(InstitutionReportController.GetInstitutionReport), nameof(InstitutionReportController.GetInstitutionReportSummary), nameof(InstitutionReportController.GetInstitutionReportOptions)];
            Assert.Equal(expected.Order(), actions.Order());
        }

        [Fact]
        public void Query_CarriesNoScopeOrAuditColumn()
        {
            string[] names = [.. typeof(InstitutionReportQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CongregationId", names);
            Assert.DoesNotContain("ProvinceId", names);
            Assert.DoesNotContain("HouseId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.NotNull(typeof(InstitutionReportController).GetMethod(nameof(InstitutionReportController.GetInstitutionReport))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public async Task EveryAction_CallsItsServiceMethodOnce()
        {
            var controller = new InstitutionReportController(_service);
            var query = new InstitutionReportQueryDTO { SponsorKind = 2, IsActive = true };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInstitutionReport(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInstitutionReportSummary()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInstitutionReportOptions()));

            Assert.Equal([nameof(IInstitutionReportService.GetReportAsync), nameof(IInstitutionReportService.GetSummaryAsync), nameof(IInstitutionReportService.GetOptionsAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = new InstitutionReportController(_service);

            Assert.Equal(http, ActionResults.StatusOf(await controller.GetInstitutionReport(new InstitutionReportQueryDTO())));
            Assert.Equal(http, ActionResults.StatusOf(await controller.GetInstitutionReportSummary()));
            Assert.Equal(http, ActionResults.StatusOf(await controller.GetInstitutionReportOptions()));
        }

        [Fact]
        public void Class_IsProvincialOnlyLikeTheInstitutionsPage()
        {
            Assert.True(typeof(InstitutionReportController).GetCustomAttribute<FeatureAccessAttribute>()!.ProvincialOnly);
            Assert.Equal(typeof(InstitutionController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature, typeof(InstitutionReportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }
    }
}
