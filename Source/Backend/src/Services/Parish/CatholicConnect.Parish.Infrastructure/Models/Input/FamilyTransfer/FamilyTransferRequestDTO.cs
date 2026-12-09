namespace CatholicConnect.Parish.Infrastructure.Models.Input.FamilyTransfer
{
    /// <summary>
    /// The status of a family transfer request (Parish.FamilyTransferRequest.Status).
    /// </summary>
    public enum FamilyTransferState: byte
    {
        /// <summary>Waiting for the source parish.</summary>
        PendingSource = 1,

        /// <summary>Approved by the source parish, waiting for the destination parish.</summary>
        PendingDestination = 2,

        /// <summary>Sent back for correction; the requester or the source staff correct and resubmit it.</summary>
        Returned = 3,

        /// <summary>Rejected by the source or the destination parish.</summary>
        Rejected = 4,

        /// <summary>Canceled by the requester or the source staff.</summary>
        Canceled = 5,

        /// <summary>Accepted by the destination parish: the family moved.</summary>
        Completed = 6
    }

    /// <summary>
    /// Which requests the staff list shows.
    /// </summary>
    public enum FamilyTransferBox: byte
    {
        /// <summary>The requests the parish sends (its families leaving).</summary>
        Outgoing = 1,

        /// <summary>The requests the parish receives (once the source approved).</summary>
        Incoming = 2
    }

    /// <summary>
    /// The fields a request and its correction share: the destination, the reason, the proposed date and the remarks.
    /// </summary>
    public class FamilyTransferRequestBaseDTO
    {
        /// <summary>
        /// Gets or sets the destination parish (a live main parish of any diocese).
        /// </summary>
        public int ToParishId { get; set; }

        /// <summary>
        /// Gets or sets the reason (required).
        /// </summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the proposed transfer date (optional, information only: the family moves at acceptance).
        /// </summary>
        public DateTime? ProposedOn { get; set; }

        /// <summary>
        /// Gets or sets the remarks (optional).
        /// </summary>
        public string? Remarks { get; set; }
    }

    /// <summary>
    /// A transfer request made by parish staff for a family of the parish.
    /// </summary>
    public class FamilyTransferRequestDTO: FamilyTransferRequestBaseDTO
    {
        /// <summary>
        /// Gets or sets the family.
        /// </summary>
        public int FamilyId { get; set; }
    }

    /// <summary>
    /// A transfer request made by the Head of Family for the own family (the family comes from the token).
    /// </summary>
    public class MyFamilyTransferRequestDTO: FamilyTransferRequestBaseDTO
    {
    }

    /// <summary>
    /// The correction of a returned request.
    /// </summary>
    public class FamilyTransferUpdateDTO: FamilyTransferRequestBaseDTO
    {
        /// <summary>
        /// Gets or sets the request.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the staff list: the shared paging, search and sort, the box and an optional status filter.
    /// </summary>
    public class FamilyTransferQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the box (outgoing or incoming).
        /// </summary>
        public FamilyTransferBox Box { get; set; } = FamilyTransferBox.Outgoing;

        /// <summary>
        /// Gets or sets the status filter; null lists every status.
        /// </summary>
        public FamilyTransferState? Status { get; set; }
    }

    /// <summary>
    /// Query of the destination picker: the shared paging and search.
    /// </summary>
    public class FamilyTransferDestinationQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// One request: cancel.
    /// </summary>
    public class FamilyTransferItemDTO
    {
        /// <summary>
        /// Gets or sets the request.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The approval (source) or the acceptance (destination), with an optional note.
    /// </summary>
    public class FamilyTransferDecisionDTO: FamilyTransferItemDTO
    {
        /// <summary>
        /// Gets or sets the note (optional for an approval or an acceptance).
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The return for correction or the rejection: the reason is required.
    /// </summary>
    public class FamilyTransferReasonDTO: FamilyTransferDecisionDTO
    {
    }
}
