namespace CatholicConnect.Parish.Infrastructure.Models.Input.ClusterDashboard
{
    /// <summary>
    /// Query of the Cluster Dashboard: the parish the figures are narrowed to and the period of the sacrament and request counts.
    /// </summary>
    public class ClusterDashboardQueryDTO
    {
        /// <summary>
        /// Gets or sets the parish of the cluster the figures, events and approvals are narrowed to, or null for every parish of the cluster.
        /// A parish outside the cluster selects nothing (the procedure matches it against the cluster's parishes).
        /// </summary>
        public int? FilterParishId { get; set; }

        /// <summary>
        /// Gets or sets the first day of the period (ISO date).
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day of the period (ISO date).
        /// </summary>
        public DateTime? DateTo { get; set; }
    }
}
