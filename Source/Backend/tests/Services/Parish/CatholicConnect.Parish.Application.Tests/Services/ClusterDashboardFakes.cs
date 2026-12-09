namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IClusterDashboardRepository: a configured dashboard, the last query and an optional failure.
    /// </summary>
    public sealed class FakeClusterDashboardRepository: IClusterDashboardRepository
    {
        /// <summary>Gets or sets the dashboard answered.</summary>
        public ClusterDashboardResult Dashboard { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether the call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the query of the last call, or null when there was none.</summary>
        public ClusterDashboardQueryDTO? LastQuery { get; private set; }

        /// <summary>Records the query and answers the configured dashboard.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The dashboard.</returns>
        public Task<ClusterDashboardResult> GetAsync(ClusterDashboardQueryDTO query)
        {
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Dashboard);
        }
    }
}
