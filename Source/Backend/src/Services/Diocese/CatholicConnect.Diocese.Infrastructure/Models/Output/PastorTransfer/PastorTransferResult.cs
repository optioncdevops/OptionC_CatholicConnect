namespace CatholicConnect.Diocese.Infrastructure.Models.Output.PastorTransfer
{
    /// <summary>
    /// A pastor, associate pastor or assistant pastor as the transfer list shows him (Diocese.usp_PastorTransfer_Manage ActionId 2). It is a type of its own: Dapper caches the
    /// reader of a procedure per result type, so the list row, the parish option and the transfer outcome of the same procedure must be different classes.
    /// </summary>
    public class PastorTransferSummaryResult
    {
        /// <summary>Gets or sets the identifier of the person (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the identifier of the parish the person serves, or null when he is not posted.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish as "Name, City", or null when the person is not posted.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the identifier of the current role (6, 11 or 12).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the name of the current role.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person is the parish priest of the parish he serves (the grid then shows "Parish Priest" as the role).</summary>
        public bool IsParishPriest { get; set; }

        /// <summary>Gets or sets the date the open posting started, or null when the person has none.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the time in post as text (for example "2 Years 3 Months 4 Days"), computed by the service from DateFrom; empty when the person has no posting.</summary>
        public string YearsInPost { get; set; } = string.Empty;

        /// <summary>Gets or sets the cluster the person serves (the cluster of his open posting, script 851), or null when he was posted to a parish.</summary>
        public int? ClusterId { get; set; }

        /// <summary>Gets or sets the name of the cluster the person serves, or null when he was posted to a parish.</summary>
        public string? ClusterName { get; set; }
    }

    /// <summary>
    /// A cluster a person may be posted to (Diocese.usp_PastorTransfer_Manage ActionId 4): the Transfer To list when the Type is "Cluster Parish". The person goes to the main
    /// parish of the cluster.
    /// </summary>
    public class PastorTransferClusterResult
    {
        /// <summary>Gets or sets the cluster identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the cluster name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of the main parish of the cluster (where a person posted to the cluster serves).</summary>
        public int MainParishId { get; set; }

        /// <summary>Gets or sets the name of the main parish.</summary>
        public string MainParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the main parish.</summary>
        public string? MainParishCity { get; set; }
    }

    /// <summary>
    /// A parish a person may be transferred to (Diocese.usp_PastorTransfer_Manage ActionId 3).
    /// </summary>
    public class PastorTransferParishResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the parish.</summary>
        public string? City { get; set; }
    }

    /// <summary>
    /// The one row a transfer answers with (Diocese.usp_PastorTransfer_Manage ActionId 1).
    /// </summary>
    public class PastorTransferOutcomeResult
    {
        /// <summary>Gets or sets the number of people moved (0 when every row was already in place), or a negative <see cref="PastorTransferStatus"/> code.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the person the negative code is about, or null when it is about no single person.</summary>
        public int? ErrorUserId { get; set; }
    }

    /// <summary>
    /// The negative result codes of the transfer action of Diocese.usp_PastorTransfer_Manage (a zero or positive Result is the number of people moved).
    /// </summary>
    public enum PastorTransferStatus
    {
        /// <summary>The target cluster is not a live cluster of the diocese (script 851).</summary>
        ClusterInvalid = -9,

        /// <summary>A parallel change collided with the transfer: nothing was saved, the call may be repeated.</summary>
        Collided = -8,

        /// <summary>The call holds no move.</summary>
        NoMoves = -7,

        /// <summary>Two parish priests (role 6 as parish priest) are sent to the same parish.</summary>
        PastorConflict = -6,

        /// <summary>The target parish is not a live main parish of the diocese.</summary>
        ParishInvalid = -5,

        /// <summary>A person appears twice in the call.</summary>
        PersonRepeated = -4,

        /// <summary>The target role is not 6, 11 or 12.</summary>
        RoleInvalid = -3,

        /// <summary>A person is not a live active pastor, associate pastor or assistant pastor of the diocese.</summary>
        PersonInvalid = -2
    }
}
