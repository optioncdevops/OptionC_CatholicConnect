namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Cluster
{
    /// <summary>
    /// The columns every output of a cluster shows (Diocese.usp_Cluster_Manage): its identifier, Id, name and main parish.
    /// </summary>
    public class ClusterBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the Id shown on the screens (dbo.Cluster.Code).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of the main parish.</summary>
        public int MainParishId { get; set; }

        /// <summary>Gets or sets the name of the main parish.</summary>
        public string MainParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A cluster as the list shows it (ActionId 5): the base columns, the number and the names of its parishes, and its parish priest.
    /// </summary>
    public class ClusterSummaryResult: ClusterBaseResult
    {
        /// <summary>Gets or sets the number of parishes of the cluster, the main parish included.</summary>
        public int ParishCount { get; set; }

        /// <summary>Gets or sets the names of the parishes of the cluster, comma separated and sorted by name.</summary>
        public string? ParishNames { get; set; }

        /// <summary>Gets or sets the name of the parish priest posted to the cluster by Pastor Transfer, or null when there is none.</summary>
        public string? PriestName { get; set; }
    }

    /// <summary>
    /// One parish of a cluster (ActionId 4, second result set).
    /// </summary>
    public class ClusterParishResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the parish.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish is the main parish of the cluster.</summary>
        public bool IsMainParish { get; set; }
    }

    /// <summary>
    /// One person serving a cluster now (ActionId 4, third result set): an open posting of Pastor Transfer to the cluster.
    /// </summary>
    public class ClusterClergyResult
    {
        /// <summary>Gets or sets the person (dbo.UserDetails.Id).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the role of the posting (6, 11 or 12).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the role as shown: "Parish Priest" for a parish priest posting, otherwise the role name.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the posting started.</summary>
        public DateTime DateFrom { get; set; }
    }

    /// <summary>
    /// A cluster with every field of the edit form (ActionId 4): the base columns, the notes, its parishes and the clergy serving it.
    /// </summary>
    public class ClusterResult: ClusterBaseResult
    {
        /// <summary>Gets or sets the notes (rich text), or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the parish priest of the cluster (script 857), or null when there is none.</summary>
        public int? PastorId { get; set; }

        /// <summary>Gets or sets the name of the parish priest of the cluster, or null.</summary>
        public string? PastorName { get; set; }

        /// <summary>Gets or sets the parishes of the cluster, the main parish first.</summary>
        public List<ClusterParishResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the clergy serving the cluster now, the parish priest first.</summary>
        public List<ClusterClergyResult> Clergy { get; set; } = [];
    }

    /// <summary>
    /// A parish of the Parishes and Main Parish lists of the cluster form (ActionId 6): "Name (City)" and the cluster it already belongs to.
    /// </summary>
    public class ClusterParishOptionResult: LookupResult
    {
        /// <summary>Gets or sets the cluster the parish belongs to, or null when it is free (the form offers a parish of another cluster as taken).</summary>
        public int? ClusterId { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish has a parish priest (script 857): such a parish can be added to no cluster.</summary>
        public bool HasParishPriest { get; set; }
    }

    /// <summary>
    /// A pastor of the Parish Priest list of the cluster form (ActionId 6, third result set, script 857): a free pastor, or the parish priest of a cluster.
    /// </summary>
    public class ClusterPastorOptionResult: LookupResult
    {
        /// <summary>Gets or sets the cluster he is the parish priest of, or null for a free pastor (the form offers the free pastors and the cluster's own one).</summary>
        public int? ClusterId { get; set; }
    }

    /// <summary>
    /// The lists of the cluster form: the parishes, the pastors, and whether the diocese generates the Id (and its prefix).
    /// </summary>
    public class ClusterOptionsResult: CodeSettingResult
    {
        /// <summary>Gets or sets the live main parishes of the diocese.</summary>
        public List<ClusterParishOptionResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the pastors of the Parish Priest field.</summary>
        public List<ClusterPastorOptionResult> Pastors { get; set; } = [];
    }

    /// <summary>
    /// The one row an add or update answers with (ActionIds 1 and 2): the new identifier, 1 or a negative <see cref="ClusterSaveStatus"/>, and the parish a code -4 is about.
    /// </summary>
    public class ClusterSaveOutcomeResult
    {
        /// <summary>Gets or sets the new identifier (add), 1 (update) or a negative status.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the name of the parish a code -4 (in another cluster) or -10 (has a parish priest) is about, or null.</summary>
        public string? ParishName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Cluster_Manage (an add returns the new identifier when it succeeds).
    /// </summary>
    public enum ClusterSaveStatus
    {
        /// <summary>A cluster with the same Id exists in the diocese.</summary>
        CodeExists = -99,

        /// <summary>The parish priest chosen is not an active Pastor of the diocese who serves no parish (script 857).</summary>
        PastorNotAvailable = -11,

        /// <summary>A parish added to the cluster, or the main parish of a cluster with a parish priest, already has a parish priest (script 857).</summary>
        ParishHasPriest = -10,

        /// <summary>Clergy serve the cluster (open postings of Pastor Transfer), so it cannot be deleted.</summary>
        HasClergy = -9,

        /// <summary>The main parish cannot change while clergy serve the cluster.</summary>
        MainParishLocked = -8,

        /// <summary>The cluster holds fewer than two parishes.</summary>
        TooFewParishes = -7,

        /// <summary>A parish is not a live main parish of the diocese.</summary>
        ParishInvalid = -6,

        /// <summary>The main parish is not one of the parishes of the cluster.</summary>
        MainParishNotInCluster = -5,

        /// <summary>A parish is already in another cluster.</summary>
        ParishInOtherCluster = -4,

        /// <summary>The Id is required because the diocese does not generate Ids.</summary>
        CodeRequired = -3,

        /// <summary>No such cluster in the diocese.</summary>
        NotFound = 0,

        /// <summary>The cluster was updated or deleted.</summary>
        Done = 1
    }
}
