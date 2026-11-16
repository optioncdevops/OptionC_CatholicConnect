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
    /// Query of the transfer list: paging, search (prefix of the first or last name), sort (firstName, lastName, parishName, roleName, dateFrom) and an optional parish filter.
    /// Bound from the query string of PastorTransferController.GetTransferPastors.
    /// </summary>
    public class PastorTransferQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the parish the list is limited to, or null (or 0) for every parish of the diocese.
        /// </summary>
        public int? ParishId { get; set; }
    }
}
