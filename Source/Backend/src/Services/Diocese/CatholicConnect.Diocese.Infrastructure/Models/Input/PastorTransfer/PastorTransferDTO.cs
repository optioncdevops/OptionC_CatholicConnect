namespace CatholicConnect.Diocese.Infrastructure.Models.Input.PastorTransfer
{
    /// <summary>
    /// One move of a transfer: a pastor, associate pastor or assistant pastor, the parish he goes to and the role he holds there. The property names are the JSON names
    /// Diocese.usp_PastorTransfer_Manage reads. People who stay where they are are not sent.
    /// </summary>
    public class PastorTransferMoveDTO
    {
        /// <summary>
        /// Gets or sets the person to move (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the parish the person goes to (dbo.Parish.Id of a live main parish of the diocese).
        /// </summary>
        public int TargetParishId { get; set; }

        /// <summary>
        /// Gets or sets the role the person holds in the target parish: 6 Pastor, 11 Associate Pastor or 12 Assistant Pastor.
        /// </summary>
        public int TargetRoleId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a role 6 move makes the person the parish priest of the target parish (true, the default when the field is not sent: the
        /// current parish priest is detached unless he is moved too) or one of its pastors (false: a dbo.ParishClergy role 6 row). Ignored for roles 11 and 12.
        /// </summary>
        public bool AsParishPriest { get; set; } = true;

        /// <summary>
        /// Gets or sets the cluster the person is posted to (dbo.Cluster.Id of a live cluster of the diocese; the Type "Cluster Parish" of the page), or null for a move to a
        /// parish. With a cluster the person goes to the cluster's main parish (the procedure resolves it; TargetParishId carries the main parish the page showed) and serves the
        /// whole cluster (script 851).
        /// </summary>
        public int? TargetClusterId { get; set; }
    }

    /// <summary>
    /// Input DTO of a transfer. Bound from the request body of PastorTransferController.TransferPastors. The diocese and the user who transfers are never part of the body.
    /// </summary>
    public class PastorTransferDTO
    {
        /// <summary>
        /// Gets or sets the moves of the transfer (1 to 200 people, each at most once).
        /// </summary>
        public List<PastorTransferMoveDTO> Moves { get; set; } = [];
    }

    /// <summary>
    /// Query of the transfer list: paging, search (prefix of the first or last name), sort (firstName, lastName, parishName, roleName, dateFrom) and the Type filter
    /// (script 857, replacing the parish filter). Bound from the query string of PastorTransferController.GetTransferPastors.
    /// </summary>
    public class PastorTransferQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the Type filter: Parish lists the people who are not posted to a cluster, Cluster the people posted to a cluster; null lists everyone.
        /// </summary>
        public PastorTransferType? TransferType { get; set; }
    }

    /// <summary>
    /// The Type of the transfer page (script 857): what the list shows and where its people are moved to.
    /// </summary>
    public enum PastorTransferType
    {
        /// <summary>Parish: the people who are not posted to a cluster; they are moved to a parish.</summary>
        Parish = 1,

        /// <summary>Cluster Parish: the people posted to a cluster; they are moved to a cluster.</summary>
        Cluster = 2
    }
}
