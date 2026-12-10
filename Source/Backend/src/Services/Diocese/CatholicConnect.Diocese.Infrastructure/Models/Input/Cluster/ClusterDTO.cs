namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Cluster
{
    /// <summary>
    /// The columns every cluster save sends: the name, the parishes of the cluster, which of them is the main parish, and the notes.
    /// </summary>
    public class ClusterBaseDTO
    {
        /// <summary>
        /// Gets or sets the cluster name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parishes of the cluster (live main parishes of the diocese, the main parish included; two to ClusterLimits.MaxParishes, each once).
        /// </summary>
        public List<int> ParishIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the main parish of the cluster; it must be one of ParishIds.
        /// </summary>
        public int MainParishId { get; set; }

        /// <summary>
        /// Gets or sets the notes (rich text, sanitised by the service), or null.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets the parish priest of the cluster (script 857): an active Pastor of the diocese who serves no parish, or the cluster's own parish priest; null for none.
        /// The procedure makes him the parish priest of the main parish with Parish portal sign-in, and an update without one releases the current parish priest.
        /// </summary>
        public int? PastorId { get; set; }
    }

    /// <summary>
    /// Input DTO to add a cluster: the base columns plus the Id (required only when the diocese does not generate Ids).
    /// </summary>
    public class ClusterDTO: ClusterBaseDTO
    {
        /// <summary>
        /// Gets or sets the cluster Id (dbo.Cluster.Code); ignored when the diocese generates Ids.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a cluster: the base columns plus the identifier. The Id (code) is not changed by an update.
    /// </summary>
    public class ClusterUpdateDTO: ClusterBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the cluster to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the cluster list: paging, search (anywhere in the Id, the name or the name of a parish of the cluster), sort (code, name, mainParishName, parishCount)
    /// and the "Parish" filter (the cluster that holds that parish).
    /// </summary>
    public class ClusterQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the parish the list is filtered on, or null for every cluster.
        /// </summary>
        public int? ParishId { get; set; }
    }
}
