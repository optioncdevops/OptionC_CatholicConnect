namespace CatholicConnect.Donor.Infrastructure.Models.Output.Commitment
{
    /// <summary>
    /// One row of My Commitments (Donor.usp_Commitment_Manage ActionId 5): an open item pledge (KindId 1) or an unpaid money pledge (KindId 2).
    /// </summary>
    public class CommitmentResult
    {
        /// <summary>Gets or sets 1 for an item pledge, 2 for a money pledge.</summary>
        public int KindId { get; set; }

        /// <summary>Gets or sets the item pledge (0 for a money pledge).</summary>
        public int CommitmentId { get; set; }

        /// <summary>Gets or sets the money pledge (0 for an item pledge).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name ("" when the event no longer exists).</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the event's organisation.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets 1 individual, 2 group.</summary>
        public int DonorTypeId { get; set; }

        /// <summary>Gets or sets the group of a group pledge (else 0).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item of an item pledge.</summary>
        public int? ItemId { get; set; }

        /// <summary>Gets or sets the item name, or "Cash" for a money pledge (legacy).</summary>
        public string GiftName { get; set; } = string.Empty;

        /// <summary>Gets or sets the pledged quantity (null for a money pledge).</summary>
        public int? CommittedQuantity { get; set; }

        /// <summary>Gets or sets the committed date (the scheduled date of a money pledge).</summary>
        public DateTime? CommittedOn { get; set; }

        /// <summary>Gets or sets the amount of a money pledge (null for an item pledge).</summary>
        public decimal? Amount { get; set; }
    }

    /// <summary>
    /// One event the signed-in donor can pledge to (ActionId 2): a fund-raising, not-deleted event of one of his organisations.
    /// </summary>
    public class CommitmentEventResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the organisation of the event.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the shown status (1 Planning, 2 Active, 3 Completed, 4 Suspended).</summary>
        public int StatusId { get; set; }
    }

    /// <summary>
    /// The event header of the pledge form (ActionId 4, result set 2).
    /// </summary>
    public class PledgeFormEventResult: CommitmentEventResult
    {
        /// <summary>Gets or sets the location.</summary>
        public string Location { get; set; } = string.Empty;
    }

    /// <summary>
    /// One offered item of the pledge form (ActionId 4, result set 3) with the caller's open pledge of it.
    /// </summary>
    public class PledgeFormItemResult
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the required quantity.</summary>
        public int RequiredQuantity { get; set; }

        /// <summary>Gets or sets the purpose.</summary>
        public string? Purpose { get; set; }

        /// <summary>Gets or sets the first day the item is needed.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day the item is needed.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets every receipt of the item (in-hand gifts and confirmed pledges).</summary>
        public int RaisedQuantity { get; set; }

        /// <summary>Gets or sets the caller's receipts of the item.</summary>
        public int DonatedQuantity { get; set; }

        /// <summary>Gets or sets the caller's open pledge of the item (null when none).</summary>
        public int? CommitmentId { get; set; }

        /// <summary>Gets or sets the quantity of the open pledge.</summary>
        public int? CommittedQuantity { get; set; }

        /// <summary>Gets or sets the date of the open pledge.</summary>
        public DateTime? CommittedOn { get; set; }

        /// <summary>Gets or sets the donor type of the open pledge.</summary>
        public int? DonorTypeId { get; set; }

        /// <summary>Gets or sets the group of the open pledge (0 for an individual pledge).</summary>
        public int? GroupId { get; set; }
    }

    /// <summary>
    /// One joined group of the caller (ActionId 4, result set 4).
    /// </summary>
    public class PledgeFormGroupResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is a family group.</summary>
        public bool IsFamilyGroup { get; set; }
    }

    /// <summary>
    /// The pledge form of one event: the event, the offered items with the caller's open pledges, and the caller's joined groups.
    /// </summary>
    public class PledgeFormResult
    {
        /// <summary>Gets or sets the event.</summary>
        public PledgeFormEventResult Event { get; set; } = new();

        /// <summary>Gets or sets the offered items.</summary>
        public List<PledgeFormItemResult> Items { get; set; } = [];

        /// <summary>Gets or sets the caller's joined groups.</summary>
        public List<PledgeFormGroupResult> Groups { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of a pledge save (ActionId 1).
    /// </summary>
    public class CommitmentSaveResult
    {
        /// <summary>Gets or sets the outcome code (DonationOutcome).</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the pledges added or updated.</summary>
        public int SavedCount { get; set; }

        /// <summary>Gets or sets the open pledges removed by a quantity of 0.</summary>
        public int RemovedCount { get; set; }
    }

    /// <summary>
    /// The outcome row of a My Commitments delete (ActionId 3).
    /// </summary>
    public class CommitmentDeleteResult
    {
        /// <summary>Gets or sets the outcome code (DonationOutcome).</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the item pledge (0 when a money pledge was named).</summary>
        public int CommitmentId { get; set; }

        /// <summary>Gets or sets the money pledge (0 when an item pledge was named).</summary>
        public int DonationId { get; set; }
    }
}
