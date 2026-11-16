namespace CatholicConnect.Donor.Infrastructure.Models.Input.Donation
{
    /// <summary>
    /// Query DTO of the Donation Details lists (online, in-hand, cheques): paging, sorting and the legacy filters. Search is accepted and ignored.
    /// </summary>
    public class DonationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the donor (type 1) or the group (type 2) to list; empty = all.</summary>
        public int? DonatedBy { get; set; }

        /// <summary>Gets or sets the event; empty = all, 0 = organisation donations only.</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the shown status of the event (1 to 4); organisation donations are left out when it is set.</summary>
        public int? EventStatusId { get; set; }

        /// <summary>Gets or sets the first day (inclusive).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (inclusive).</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query DTO of the online donation history of one row of the online list.
    /// </summary>
    public class DonationHistoryQueryDTO
    {
        /// <summary>Gets or sets the donor type: 1 Individual, 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the donor (the member for a group row).</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the group (type 2).</summary>
        public int? GroupId { get; set; }

        /// <summary>Gets or sets the event; 0 = organisation donations.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the first day (inclusive).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (inclusive).</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Input DTO of a cheque approve or reject: only a Submitted cheque changes; a reject needs a reason.
    /// </summary>
    public class ChequeStatusDTO
    {
        /// <summary>Gets or sets the cheque (Donor.Ref_InHandChequeDetails.Ref_InHandChequeId).</summary>
        public int ChequeId { get; set; }

        /// <summary>Gets or sets a value indicating whether the cheque is approved (true) or rejected (false).</summary>
        public bool Approve { get; set; }

        /// <summary>Gets or sets the reason of a reject (required on a reject, at most 500).</summary>
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Query DTO of the single donor donations view: the donor and paging (sortBy "date", newest first unless sortDescending is false with it).
    /// </summary>
    public class DonorDonationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the donor (a member of the organisation).</summary>
        public int DonorId { get; set; }
    }

    /// <summary>
    /// Query DTO of the group donations dialog: the group and paging.
    /// </summary>
    public class GroupDonationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the group (a group of the organisation).</summary>
        public int GroupId { get; set; }
    }
}
