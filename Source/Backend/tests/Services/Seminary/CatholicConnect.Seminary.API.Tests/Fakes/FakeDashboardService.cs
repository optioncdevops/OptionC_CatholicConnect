namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IDashboardService for the controller tests: every call is counted and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeDashboardService: IDashboardService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Records GetDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDashboardAsync()
        {
            Calls++;
            return Task.FromResult(Answer);
        }
    }
}
