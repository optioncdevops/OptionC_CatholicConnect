namespace CatholicConnect.Institution.Application.Tests.Services.ComplianceRenewal
{
    /// <summary>
    /// Tests for <see cref="ComplianceRenewalService"/> (the Compliance Renewals list and the dashboard counts, IN5): the reads pass the query on and the token guard and a
    /// database failure answer their status codes.
    /// </summary>
    public class ComplianceRenewalServiceTests
    {
        private readonly FakeComplianceRenewalRepository _renewals = new();

        /// <summary>
        /// Builds the service under test on the fake repository.
        /// </summary>
        /// <param name="user">The signed-in user, or null for Admin 2 of institution 14.</param>
        /// <returns>The service.</returns>
        private ComplianceRenewalService Service(UserContextData? user = null)
        {
            return new ComplianceRenewalService(_renewals, user ?? TestData.Token(14, 2), NullLogger<ComplianceRenewalService>.Instance);
        }

        [Fact]
        public async Task GetListAsync_ValidQuery_PassesTheQueryOn()
        {
            var query = new ComplianceRenewalQueryDTO { Window = 30 };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(query, Assert.Single(_renewals.Queries));
        }

        [Fact]
        public async Task GetSummaryAsync_ValidToken_AnswersTheCounts()
        {
            var result = await Service().GetSummaryAsync();

            Assert.Same(_renewals.Summary, result.ResultData);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task GetSummaryAsync_NoToken_AnswersUnAuthorized()
        {
            var result = await Service(new UserContextData()).GetSummaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetListAsync_DatabaseFails_AnswersInternalServerError()
        {
            _renewals.Throws = true;

            var result = await Service().GetListAsync(new ComplianceRenewalQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
