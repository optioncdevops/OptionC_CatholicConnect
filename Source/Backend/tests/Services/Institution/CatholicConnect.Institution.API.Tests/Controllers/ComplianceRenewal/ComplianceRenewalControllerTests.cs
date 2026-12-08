namespace CatholicConnect.Institution.API.Tests.Controllers.ComplianceRenewal
{
    /// <summary>
    /// Tests for <see cref="ComplianceRenewalController"/> (Compliance Renewals page and dashboard card, IN5): authorized, guarded by the Compliance Renewals right (feature 6),
    /// read only, and each action calls its service method once.
    /// </summary>
    public class ComplianceRenewalControllerTests
    {
        private readonly FakeComplianceRenewalService _service = new();

        [Fact]
        public void Class_IsAuthorizedGuardedByComplianceRenewalsAndReadOnly()
        {
            var type = typeof(ComplianceRenewalController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.ComplianceRenewals, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Single(method.GetCustomAttributes<HttpGetAttribute>());
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            }
        }

        [Fact]
        public async Task GetComplianceRenewals_PassesTheQuery()
        {
            var query = new ComplianceRenewalQueryDTO { Window = 30, ItemKind = 1 };

            var result = await ActionResults.WithContext(new ComplianceRenewalController(_service)).GetComplianceRenewals(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetComplianceSummary_CallsTheService()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await ActionResults.WithContext(new ComplianceRenewalController(_service)).GetComplianceSummary();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IComplianceRenewalService.GetSummaryAsync)], _service.Calls);
        }
    }
}
