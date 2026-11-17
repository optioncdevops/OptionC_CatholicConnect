namespace CatholicConnect.Donor.Infrastructure.Models.Input.Pledge
{
    /// <summary>
    /// Query DTO of the Pledges tab: paging, the sort (event, the default; donor; date) and the legacy filters event and donor type. Search is
    /// accepted and ignored.
    /// </summary>
    public class PledgeQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the event; empty = all.</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;
    }

    /// <summary>
    /// Query DTO of the Pledge Status tab: paging and the event filter (sorted by event and item name).
    /// </summary>
    public class PledgeStatusQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the event; empty = all.</summary>
        public int? EventId { get; set; }
    }

    /// <summary>
    /// Query DTO of the Confirm Donation page: the donor, the event and the donor type of the pledges to confirm.
    /// </summary>
    public class PledgeConfirmationQueryDTO
    {
        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;
    }

    /// <summary>
    /// Input DTO of a confirmation: the event and the received rows (only the rows given a quantity). The organisation comes from the token.
    /// </summary>
    public class PledgeConfirmDTO
    {
        /// <summary>Gets or sets the event of the pledges.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the received rows.</summary>
        public List<ReceiptLineDTO> Lines { get; set; } = [];
    }

    /// <summary>
    /// One received row: the open pledge, the received quantity (1 to 9,999), the estimate (0.00 to 99,999,999.99) and the receiver (an Admin of
    /// the organisation).
    /// </summary>
    public class ReceiptLineDTO
    {
        /// <summary>Gets or sets the open pledge (Donor.Commitments.CommitmentId).</summary>
        public int CommitmentId { get; set; }

        /// <summary>Gets or sets the received quantity.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the estimate of the received items.</summary>
        public decimal EstimatedAmount { get; set; }

        /// <summary>Gets or sets the receiver (an Admin of the organisation).</summary>
        public int ReceivedBy { get; set; }
    }
}
