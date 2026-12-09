namespace CatholicConnect.Congregation.API.Tests.Controllers.InstitutionCompliance
{
    /// <summary>
    /// Tests for <see cref="InstitutionComplianceController"/> of the Congregation API (Institutions phase IN5): a token is required, both actions are GETs guarded by the right of the
    /// Institutions report (feature 8, Provincial only, controller level), the query carries no scope or audit column (the scope comes from the token), each action calls its service method once
    /// and the status is mapped.
    /// </summary>
    public class InstitutionComplianceControllerTests
    {
        private readonly FakeInstitutionComplianceService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheRightOfTheInstitutionsReport()
        {
            var access = typeof(InstitutionComplianceController).GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(typeof(InstitutionComplianceController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(access);
            Assert.Equal(typeof(InstitutionReportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature, access.Feature);
            Assert.Equal(CongregationFeature.Institutions, access.Feature);
            Assert.True(access.ProvincialOnly);
            Assert.Null(typeof(InstitutionComplianceController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheTwoReads()
        {
            var type = typeof(InstitutionComplianceController);
            string[] actions = [.. type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            string[] expected = [nameof(InstitutionComplianceController.GetInstitutionCompliance), nameof(InstitutionComplianceController.GetInstitutionComplianceSummary)];
            Assert.Equal(expected.Order(), actions.Order());
            foreach (string action in actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
                Assert.Null(type.GetMethod(action)!.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public void Query_CarriesNoScopeOrAuditColumn()
        {
            string[] names = [.. typeof(InstitutionComplianceQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CongregationId", names);
            Assert.DoesNotContain("ProvinceId", names);
            Assert.DoesNotContain("HouseId", names);
            Assert.DoesNotContain("UserId", names);
        }

        [Fact]
        public async Task EveryAction_CallsItsServiceMethodOnce()
        {
            var controller = new InstitutionComplianceController(_service);
            var query = new InstitutionComplianceQueryDTO { ComplianceStatus = 3 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInstitutionCompliance(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInstitutionComplianceSummary()));
            Assert.Equal([nameof(IInstitutionComplianceService.GetReportAsync), nameof(IInstitutionComplianceService.GetSummaryAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = new InstitutionComplianceController(_service);

            Assert.Equal(http, ActionResults.StatusOf(await controller.GetInstitutionCompliance(new InstitutionComplianceQueryDTO())));
            Assert.Equal(http, ActionResults.StatusOf(await controller.GetInstitutionComplianceSummary()));
        }
    }
}
