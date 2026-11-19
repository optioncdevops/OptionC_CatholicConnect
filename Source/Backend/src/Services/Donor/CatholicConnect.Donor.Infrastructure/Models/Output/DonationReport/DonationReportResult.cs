namespace CatholicConnect.Donor.Infrastructure.Models.Output.DonationReport
{
    /// <summary>
    /// The donation columns a donation report row and a Failed Donations row both show: the record, the donor contact, the event or the
    /// organisation donation, the group, the date and the amount. It is the root of its chain (base, row, report leaf: three levels, rule
    /// 0.26), so the four contact columns are declared here and again in DonorContactResult of the Donor List and Top Donor List.
    /// </summary>
    public class DonationReportBaseResult
    {
        /// <summary>Gets or sets the online donation, the in-hand header or the cheque.</summary>
        public int RecordId { get; set; }

        /// <summary>Gets or sets the donor (the member for a group row).</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets "Last, First" ("" for an unknown account).</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number.</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name ("" for an organisation donation).</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is an organisation donation (the Organization badge).</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the category name of an organisation donation ("" for an event donation).</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the group (0 for an individual donation).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name ("" when none).</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the donation date (the transaction date, or the submitted date of a cheque).</summary>
        public DateTime? DonatedOn { get; set; }

        /// <summary>Gets or sets the amount (the estimate of a gift).</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// One row of a donation report (Donor.usp_DonationReport_Manage; every row carries its names, the legacy blanking is dropped). Donation By
    /// Individuals answers this row as is.
    /// </summary>
    public class DonationReportRowResult: DonationReportBaseResult
    {
        /// <summary>Gets or sets the source of the row: 1 online, 2 in hand (with RecordId and LineId the unique key).</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the gift line (0 when none).</summary>
        public int LineId { get; set; }

        /// <summary>Gets or sets the category of an organisation donation (0 when none).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets By Cash, By Check, By CC, By eCheck or "-" ("" for a gift).</summary>
        public string DonatedAs { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the gift is a per-item (in-kind) gift.</summary>
        public bool IsInKind { get; set; }

        /// <summary>Gets or sets the item name or the gift text ("" for cash).</summary>
        public string GiftType { get; set; } = string.Empty;

        /// <summary>Gets or sets the gift quantity, or null.</summary>
        public int? Quantity { get; set; }
    }

    /// <summary>
    /// One row of the Event Based Donation report (ActionId 1) with the totals of its event and group over the whole filter.
    /// </summary>
    public class EventBasedReportRowResult: DonationReportRowResult
    {
        /// <summary>Gets or sets the sum of the event's rows.</summary>
        public decimal EventTotal { get; set; }

        /// <summary>Gets or sets the sum of the rows of the event or category and the group (declared on both grouped rows: a shared base would be a
        /// fourth level, rule 0.26).</summary>
        public decimal GroupTotal { get; set; }
    }

    /// <summary>
    /// One row of the Organization Based Donation report (ActionId 2) with the totals of its category and group over the whole filter.
    /// </summary>
    public class OrganizationBasedReportRowResult: DonationReportRowResult
    {
        /// <summary>Gets or sets the sum of the category's rows.</summary>
        public decimal CategoryTotal { get; set; }

        /// <summary>Gets or sets the sum of the rows of the event or category and the group (declared on both grouped rows: a shared base would be a
        /// fourth level, rule 0.26).</summary>
        public decimal GroupTotal { get; set; }
    }

    /// <summary>
    /// One row of Donation By Family (ActionId 3) with the member's relation.
    /// </summary>
    public class FamilyReportRowResult: DonationReportRowResult
    {
        /// <summary>Gets or sets the relation of the member in the group ("-" when none).</summary>
        public string RelationName { get; set; } = string.Empty;
    }
}
