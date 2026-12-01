namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDashboardService: answers with the configured ResultArgs and records the call.
    /// </summary>
    public sealed class FakeDashboardService: IDashboardService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetDashboardSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDashboardSummaryAsync()
        {
            Calls.Add(nameof(GetDashboardSummaryAsync));
            return Task.FromResult(Answer);
        }
    }
}
