namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDashboardRepository: answers with the summary a test sets, or throws.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the summary answered.</summary>
        public DashboardSummaryResult Summary { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Returns the configured summary.</summary>
        /// <returns>The summary.</returns>
        public Task<DashboardSummaryResult> GetDashboardSummaryAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary);
        }
    }
}
