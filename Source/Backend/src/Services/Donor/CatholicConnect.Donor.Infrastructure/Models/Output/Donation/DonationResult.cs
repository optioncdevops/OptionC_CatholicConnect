namespace CatholicConnect.Donor.Infrastructure.Models.Output.Donation
{
    /// <summary>
    /// A page of a donation list with the sum of the amounts over every row of the filter (not only the page).
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    public class DonationPagedResult<T>: PagedResult<T>
    {
        /// <summary>Gets or sets the sum of the amounts of every row of the filter.</summary>
        public decimal TotalAmount { get; set; }
    }

    /// <summary>
    /// The last result set of a donation list: the row count and the amount over every row of the filter.
    /// </summary>
    public class DonationTotalResult
    {
        /// <summary>Gets or sets the rows of the filter.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the sum of their amounts.</summary>
        public decimal TotalAmount { get; set; }
    }

    /// <summary>
    /// One row of the Online Cash list (Donor.usp_Donation_Manage ActionId 2): paid online donations summed per donor (or group and member) and event.
    /// </summary>
    public class OnlineDonationResult
    {
        /// <summary>Gets or sets the donor (the member for a group row).</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the group (0 for an individual row).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name ("" when none or unknown).</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets "Last, First" ("" for an unknown account).</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name ("" for an organisation donation).</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether these are organisation donations.</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the sum given (Funds Given).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the number of donations summed.</summary>
        public int DonationCount { get; set; }
    }

    /// <summary>
    /// One donation of the Donation History dialog (ActionId 3).
    /// </summary>
    public class OnlineHistoryItemResult
    {
        /// <summary>Gets or sets the donation (Donor.Donations.DonationId).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the transaction date.</summary>
        public DateTime DonatedOn { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the payment method as stored ("-" when empty; the Transaction Type column).</summary>
        public string PaymentMethod { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Donation History dialog: the donations and their Grand Total.
    /// </summary>
    public class OnlineHistoryResult
    {
        /// <summary>Gets or sets the donations, oldest first.</summary>
        public List<OnlineHistoryItemResult> Items { get; set; } = [];

        /// <summary>Gets or sets the Grand Total.</summary>
        public decimal TotalAmount { get; set; }
    }

    /// <summary>
    /// One row of the In-Hand Cash / Gifts list (ActionId 4): a cash donation, a gift line or an approved cheque.
    /// </summary>
    public class InHandDonationResult
    {
        /// <summary>Gets or sets the header (Donor.InKindOrCashInHand.InHandId).</summary>
        public int InHandId { get; set; }

        /// <summary>Gets or sets the gift line (0 for cash and cheques).</summary>
        public int LineId { get; set; }

        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is an organisation donation.</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the category name of an organisation donation.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the group (0 for an individual donation).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets "Last, First".</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number (digits as stored).</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets 1 cash, 2 gift, 3 cheque.</summary>
        public int DonationTypeId { get; set; }

        /// <summary>Gets or sets "By Cash", "By Check", the item name or the gift type.</summary>
        public string GiftName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the gift is per item of the event.</summary>
        public bool IsInKind { get; set; }

        /// <summary>Gets or sets the gift quantity (null for cash and cheques).</summary>
        public int? Quantity { get; set; }

        /// <summary>Gets or sets the cash, the estimate or the cheque amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the received date.</summary>
        public DateTime? DonatedOn { get; set; }
    }

    /// <summary>
    /// One row of the Checks Cleared list (ActionId 5): a cheque of any status.
    /// </summary>
    public class ChequeResult
    {
        /// <summary>Gets or sets the cheque.</summary>
        public int ChequeId { get; set; }

        /// <summary>Gets or sets the header.</summary>
        public int InHandId { get; set; }

        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is an organisation donation.</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the category name of an organisation donation.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the group (0 for an individual donation).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets "Last, First".</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the cheque number.</summary>
        public string ChequeNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the day the cheque was recorded.</summary>
        public DateTime? SubmittedOn { get; set; }

        /// <summary>Gets or sets the cheque date.</summary>
        public DateTime? ChequeDate { get; set; }

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the cheque amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets 0 Submitted, 1 Approved, 2 Rejected.</summary>
        public int StatusId { get; set; }

        /// <summary>Gets or sets the reason of a reject.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// One counted donation of the single donor view and the group donations dialog (ActionId 6 and 7).
    /// </summary>
    public class DonationRowResult
    {
        /// <summary>Gets or sets 1 online, 2 in hand.</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the online donation or the in-hand header.</summary>
        public int RecordId { get; set; }

        /// <summary>Gets or sets the gift line (0 otherwise).</summary>
        public int LineId { get; set; }

        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets "Last, First".</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number.</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is an organisation donation.</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets "{name} ({id})" of the organisation for an organisation donation, else "".</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name of an organisation donation.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the group (0 for an individual donation).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the donation date.</summary>
        public DateTime? DonatedOn { get; set; }

        /// <summary>Gets or sets 1 cash, 2 gift, 3 cheque, 4 credit card, 5 eCheck, 0 another online method.</summary>
        public int DonationTypeId { get; set; }

        /// <summary>Gets or sets "By Cash", "By Gift", "By Check", "By CC", "By eCheck" or "".</summary>
        public string DonationTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the gift is per item of the event.</summary>
        public bool IsInKind { get; set; }

        /// <summary>Gets or sets the item name or gift type of a gift.</summary>
        public string GiftName { get; set; } = string.Empty;

        /// <summary>Gets or sets the gift quantity (null unless a gift).</summary>
        public int? Quantity { get; set; }

        /// <summary>Gets or sets the cheque number of a cheque.</summary>
        public string ChequeNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// The donor block of the single donor view (Donor.fn_DonorProfile; no New York / United States default, defect 19).
    /// </summary>
    public class DonationDonorResult
    {
        /// <summary>Gets or sets the account.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number.</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets address 1.</summary>
        public string PhysicalAddress1 { get; set; } = string.Empty;

        /// <summary>Gets or sets address 2.</summary>
        public string PhysicalAddress2 { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string PhysicalCity { get; set; } = string.Empty;

        /// <summary>Gets or sets the state name ("" when none is stored).</summary>
        public string PhysicalStateName { get; set; } = string.Empty;

        /// <summary>Gets or sets the zip code.</summary>
        public string PhysicalZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country name ("" when none is stored).</summary>
        public string PhysicalCountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the donor has a photo (Donor/GetPhoto).</summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// The single donor donations view: the donor block and one page of the donations.
    /// </summary>
    public class DonorDonationsResult
    {
        /// <summary>Gets or sets the donor block.</summary>
        public DonationDonorResult Donor { get; set; } = new();

        /// <summary>Gets or sets the page of donations.</summary>
        public DonationPagedResult<DonationRowResult> Donations { get; set; } = new();
    }

    /// <summary>
    /// The outcome of a cheque approve or reject (ActionId 1).
    /// </summary>
    public class ChequeStatusSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the cheque.</summary>
        public int ChequeId { get; set; }
    }
}
