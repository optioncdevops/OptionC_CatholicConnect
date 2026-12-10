namespace CatholicConnect.Congregation.API.Tests.Controllers
{
    /// <summary>
    /// A hand-written fake of IInstitutionComplianceService (Safe Environment Compliance report, IN5): every method answers the configured ResultArgs and records its call.
    /// </summary>
    public sealed class FakeInstitutionComplianceService: IInstitutionComplianceService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReportAsync(InstitutionComplianceQueryDTO query)
        {
            Calls.Add(nameof(GetReportAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            Calls.Add(nameof(GetSummaryAsync));
            return Task.FromResult(Answer);
        }
    }
}
