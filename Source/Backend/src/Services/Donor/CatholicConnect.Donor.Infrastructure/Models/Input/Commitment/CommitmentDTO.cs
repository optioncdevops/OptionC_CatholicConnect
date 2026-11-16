namespace CatholicConnect.Donor.Infrastructure.Models.Input.Commitment
{
    /// <summary>
    /// Query DTO of My Commitments: paging and the sort (date, the default, newest first; event). Search is accepted and ignored.
    /// </summary>
    public class CommitmentQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of a pledge save of the signed-in donor (legacy save-committment): one event, individual or for one of the caller's joined
    /// groups, and one line per item. The donor is the token's user, never a body field.
    /// </summary>
    public class PledgeSaveDTO
    {
        /// <summary>Gets or sets the event (a fund-raising, not-deleted event of one of the caller's organisations).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the group of a group pledge (one of the caller's joined groups); ignored for an individual pledge.</summary>
        public int? GroupId { get; set; }

        /// <summary>Gets or sets the lines: one per item, 0 removes the open pledge of the item.</summary>
        public List<PledgeLineDTO> Lines { get; set; } = [];
    }

    /// <summary>
    /// One line of a pledge save: the item with its own id, the quantity (0 to 9,999) and the date (required when the quantity is above 0).
    /// </summary>
    public class PledgeLineDTO
    {
        /// <summary>Gets or sets the item (an offered item of the event).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the pledged quantity; 0 removes the open pledge.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the committed date (not before today; not sent when the quantity is 0).</summary>
        public DateTime? CommittedOn { get; set; }
    }

    /// <summary>
    /// Query DTO of a My Commitments delete: exactly one of the item pledge and the money pledge.
    /// </summary>
    public class CommitmentDeleteDTO
    {
        /// <summary>Gets or sets the caller's open item pledge (Donor.Commitments.CommitmentId).</summary>
        public int? CommitmentId { get; set; }

        /// <summary>Gets or sets the caller's money pledge (Donor.Donations.DonationId).</summary>
        public int? DonationId { get; set; }
    }
}
