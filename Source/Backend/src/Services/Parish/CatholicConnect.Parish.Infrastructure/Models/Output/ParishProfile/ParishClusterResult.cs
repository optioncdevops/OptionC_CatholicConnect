namespace CatholicConnect.Parish.Infrastructure.Models.Output.ParishProfile
{
    /// <summary>
    /// The cluster the signed-in user's parish belongs to (result 1 of Parish.usp_ParishCluster_Get, script 855); clusters are kept by the Diocese portal.
    /// </summary>
    public class ParishClusterResult
    {
        /// <summary>
        /// Gets or sets the cluster identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the cluster Id shown to users.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the cluster name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the main parish of the cluster.
        /// </summary>
        public int MainParishId { get; set; }

        /// <summary>
        /// Gets or sets the name of the main parish.
        /// </summary>
        public string MainParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish of the cluster (result 2 of Parish.usp_ParishCluster_Get): the main parish first, then by name.
    /// </summary>
    public class ParishClusterParishResult
    {
        /// <summary>
        /// Gets or sets the parish identifier.
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city of the parish.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this is the main parish of the cluster.
        /// </summary>
        public bool IsMainParish { get; set; }
    }

    /// <summary>
    /// A priest serving the cluster now (result 3 of Parish.usp_ParishCluster_Get): an open posting of dbo.PriestHistory with the cluster.
    /// </summary>
    public class ParishClusterClergyResult
    {
        /// <summary>
        /// Gets or sets the account of the priest.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the priest's name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role: 6 pastor, 11 associate pastor, 12 assistant pastor.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name ("Parish Priest" for the parish priest of the cluster).
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date the posting started.
        /// </summary>
        public DateTime DateFrom { get; set; }
    }

    /// <summary>
    /// The read-only Cluster card of the Parish page (Parish.usp_ParishCluster_Get, three result sets): Cluster is null and the lists are empty when the parish is in no cluster.
    /// </summary>
    public class ParishClusterDetailResult
    {
        /// <summary>
        /// Gets or sets the cluster, or null when the parish is in no cluster.
        /// </summary>
        public ParishClusterResult? Cluster { get; set; }

        /// <summary>
        /// Gets or sets the parishes of the cluster.
        /// </summary>
        public List<ParishClusterParishResult> Parishes { get; set; } = [];

        /// <summary>
        /// Gets or sets the clergy serving the cluster.
        /// </summary>
        public List<ParishClusterClergyResult> Clergy { get; set; } = [];
    }
}
