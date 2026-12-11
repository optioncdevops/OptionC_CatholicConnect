namespace CatholicConnect.Parish.Infrastructure.Models.Output.ClusterDashboard
{
    /// <summary>
    /// The cluster of the parish (result set 1 of Parish.usp_ClusterDashboard_Get).
    /// </summary>
    public class ClusterDashboardClusterResult
    {
        /// <summary>Gets or sets the cluster identifier (dbo.Cluster.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the cluster Id shown to users (dbo.Cluster.Code).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the cluster name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of the main parish.</summary>
        public int MainParishId { get; set; }

        /// <summary>Gets or sets the name of the main parish.</summary>
        public string MainParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish of the cluster (result set 2): the parish filter and the parish switch.
    /// </summary>
    public class ClusterDashboardParishResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the parish.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish is the main parish of the cluster.</summary>
        public bool IsMainParish { get; set; }

        /// <summary>Gets or sets a value indicating whether the user works in this parish now (the token's parish).</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the user's own parish.</summary>
        public bool IsHome { get; set; }
    }

    /// <summary>
    /// The figures of the Cluster Dashboard: the register counts, the sacraments and requests of the period and the open requests (result set 4, the totals).
    /// </summary>
    public class ClusterDashboardFigureBaseResult
    {
        /// <summary>Gets or sets the live families.</summary>
        public int Families { get; set; }

        /// <summary>Gets or sets the live members that are not archived.</summary>
        public int Members { get; set; }

        /// <summary>Gets or sets the live councils.</summary>
        public int Councils { get; set; }

        /// <summary>Gets or sets the live associations.</summary>
        public int Associations { get; set; }

        /// <summary>Gets or sets the live communities.</summary>
        public int Communities { get; set; }

        /// <summary>Gets or sets the institutions of the parish.</summary>
        public int Institutions { get; set; }

        /// <summary>Gets or sets the baptisms of the period.</summary>
        public int Baptisms { get; set; }

        /// <summary>Gets or sets the first holy communions of the period.</summary>
        public int FirstCommunions { get; set; }

        /// <summary>Gets or sets the confirmations of the period.</summary>
        public int Confirmations { get; set; }

        /// <summary>Gets or sets the marriages of the period.</summary>
        public int Marriages { get; set; }

        /// <summary>Gets or sets the funerals (burials) of the period.</summary>
        public int Funerals { get; set; }

        /// <summary>Gets or sets the anointings of the sick of the period.</summary>
        public int Anointings { get; set; }

        /// <summary>Gets or sets the sacrament (certificate) requests made in the period.</summary>
        public int SacramentRequests { get; set; }

        /// <summary>Gets or sets the sacrament requests waiting for a decision now.</summary>
        public int PendingSacramentRequests { get; set; }

        /// <summary>Gets or sets the mass requests waiting for a decision now.</summary>
        public int PendingMassRequests { get; set; }
    }

    /// <summary>
    /// The figures of one selected parish (result set 3).
    /// </summary>
    public class ClusterDashboardFigureResult: ClusterDashboardFigureBaseResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// An upcoming published event of a selected parish (result set 5).
    /// </summary>
    public class ClusterDashboardEventResult
    {
        /// <summary>Gets or sets the event identifier.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day of the first occurrence.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets a value indicating whether the event lasts all day.</summary>
        public bool IsAllDay { get; set; }

        /// <summary>Gets or sets the start time, or null for an all-day event.</summary>
        public TimeSpan? TimeFrom { get; set; }

        /// <summary>Gets or sets the name of the parish of the event.</summary>
        public string ParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// An open approval of a selected parish (result set 6): a sacrament request or a mass request waiting for a decision.
    /// </summary>
    public class ClusterDashboardApprovalResult
    {
        /// <summary>Gets or sets the kind: 1 sacrament request, 2 mass request.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the request identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the sacrament of a sacrament request, or the intention of a mass request.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the parish of the request.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the person who asked.</summary>
        public string RequestedByName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }
    }

    /// <summary>
    /// The answer of ClusterDashboard/GetClusterDashboard: Cluster is null and the lists are empty when the parish is in no live cluster.
    /// </summary>
    public class ClusterDashboardResult
    {
        /// <summary>Gets or sets the cluster, or null.</summary>
        public ClusterDashboardClusterResult? Cluster { get; set; }

        /// <summary>Gets or sets the parishes of the cluster (main parish first).</summary>
        public List<ClusterDashboardParishResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the figures of each selected parish.</summary>
        public List<ClusterDashboardFigureResult> Figures { get; set; } = [];

        /// <summary>Gets or sets the totals of the selected parishes.</summary>
        public ClusterDashboardFigureBaseResult Totals { get; set; } = new();

        /// <summary>Gets or sets the upcoming events of the selected parishes.</summary>
        public List<ClusterDashboardEventResult> Events { get; set; } = [];

        /// <summary>Gets or sets the open approvals of the selected parishes.</summary>
        public List<ClusterDashboardApprovalResult> Approvals { get; set; } = [];
    }
}
