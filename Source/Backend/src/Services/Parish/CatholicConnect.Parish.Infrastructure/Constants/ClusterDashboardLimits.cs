namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the Cluster Dashboard (script 856; the lists of Parish.usp_ClusterDashboard_Get have their own TOP: 20 events, 50 approvals).
    /// </summary>
    public static class ClusterDashboardLimits
    {
        /// <summary>The longest period, in days, of the sacrament and request counts (ten years).</summary>
        public const int MaxPeriodDays = 3653;
    }
}
