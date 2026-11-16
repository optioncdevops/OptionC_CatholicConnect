namespace CatholicConnect.Donor.Infrastructure.Models.Output.Pledge
{
    /// <summary>
    /// One row of the Pledges tab (Donor.usp_Commitment_Manage ActionId 6): an open item pledge (KindId 1, with its own Confirm link) or an
    /// unpaid money pledge (KindId 2) of an event of the organisation.
    /// </summary>
    public class PledgeResult
    {
        /// <summary>Gets or sets 1 for an item pledge, 2 for a money pledge.</summary>
        public int KindId { get; set; }

        /// <summary>Gets or sets the item pledge (0 for a money pledge).</summary>
        public int CommitmentId { get; set; }

        /// <summary>Gets or sets the money pledge (0 for an item pledge).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets 1 individual, 2 group.</summary>
        public int DonorTypeId { get; set; }

        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets "Last, First" ("" when the account no longer exists).</summary>
        public string DonorName { get; set; } = string.Empty;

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
    /// One row of the Pledge Status tab (ActionId 7): an item of the organisation's events with at least one pledge or receipt.
    /// </summary>
    public class PledgeStatusResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the required quantity.</summary>
        public int RequiredQuantity { get; set; }

        /// <summary>Gets or sets the open and received pledges of the item.</summary>
        public int CommittedQuantity { get; set; }

        /// <summary>Gets or sets every receipt of the item.</summary>
        public int ReceivedQuantity { get; set; }

        /// <summary>Gets or sets committed - received, never below 0.</summary>
        public int YetToReceive { get; set; }
    }

    /// <summary>
    /// The donor block of the Confirm Donation page (ActionId 8, result set 2).
    /// </summary>
    public class ConfirmationDonorResult
    {
        /// <summary>Gets or sets the donor.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number.</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the address line 1.</summary>
        public string PhysicalAddress1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the address line 2.</summary>
        public string PhysicalAddress2 { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string PhysicalCity { get; set; } = string.Empty;

        /// <summary>Gets or sets the state name ("" when none is stored).</summary>
        public string PhysicalStateName { get; set; } = string.Empty;

        /// <summary>Gets or sets the zip code.</summary>
        public string PhysicalZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country name ("" when none is stored).</summary>
        public string PhysicalCountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the donor has a photo.</summary>
        public bool HasPhoto { get; set; }

        /// <summary>Gets or sets the group of a group pledge ("" for an individual one).</summary>
        public string GroupName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The event block of the Confirm Donation page (ActionId 8, result set 3).
    /// </summary>
    public class ConfirmationEventResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets "{name} ({id})" of the organisation (legacy "Posted By").</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the start time (HH:mm:ss).</summary>
        public string? StartTime { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the end time (HH:mm:ss).</summary>
        public string? EndTime { get; set; }

        /// <summary>Gets or sets the location.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets the shown status (1 to 4).</summary>
        public int StatusId { get; set; }
    }

    /// <summary>
    /// One open pledge of the Confirm Donation grid (ActionId 8, result set 5).
    /// </summary>
    public class ConfirmationPledgeResult
    {
        /// <summary>Gets or sets the open pledge.</summary>
        public int CommitmentId { get; set; }

        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the required quantity of the item.</summary>
        public int RequiredQuantity { get; set; }

        /// <summary>Gets or sets the open pledged quantity.</summary>
        public int CommittedQuantity { get; set; }

        /// <summary>Gets or sets the committed date.</summary>
        public DateTime? CommittedOn { get; set; }

        /// <summary>Gets or sets the group of a group pledge (else 0).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One Admin of the organisation offered as Received By (ActionId 8, result set 6).
    /// </summary>
    public class ConfirmationReceiverResult
    {
        /// <summary>Gets or sets the Admin.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets "Last, First".</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Confirm Donation page: the donor, the event, its image ids, the donor's open pledges and the receivers.
    /// </summary>
    public class PledgeConfirmationResult
    {
        /// <summary>Gets or sets the donor block.</summary>
        public ConfirmationDonorResult Donor { get; set; } = new();

        /// <summary>Gets or sets the event block.</summary>
        public ConfirmationEventResult Event { get; set; } = new();

        /// <summary>Gets or sets the image ids of the event, by sort order.</summary>
        public List<int> ImageIds { get; set; } = [];

        /// <summary>Gets or sets the open pledges.</summary>
        public List<ConfirmationPledgeResult> Pledges { get; set; } = [];

        /// <summary>Gets or sets the Admins of the organisation.</summary>
        public List<ConfirmationReceiverResult> Receivers { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of a confirmation (ActionId 9).
    /// </summary>
    public class PledgeConfirmSaveResult
    {
        /// <summary>Gets or sets the outcome code (DonationOutcome).</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the receipts written (one header and gift line each).</summary>
        public int ReceiptCount { get; set; }

        /// <summary>Gets or sets the pledges closed (a receipt equal to or above the pledge).</summary>
        public int ClosedCount { get; set; }
    }
}
