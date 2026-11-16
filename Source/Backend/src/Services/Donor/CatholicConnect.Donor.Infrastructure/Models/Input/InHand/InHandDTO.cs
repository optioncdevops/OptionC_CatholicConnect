namespace CatholicConnect.Donor.Infrastructure.Models.Input.InHand
{
    /// <summary>
    /// Input DTO of an in-hand donation (Admin, legacy In Hand Cash/Gift/Check, D-A.23). The organisation and the receiver come from the token,
    /// never from the body. The donor is an existing donor (individual, or a joined member of a group) or a new donor typed in; the purpose is an
    /// event or a charitable category; the donation is cash, a gift (per item of the event, or free text) or a cheque.
    /// </summary>
    public class InHandCreateDTO
    {
        /// <summary>Gets or sets a value indicating whether the donor is typed in (Donation From: New Donor).</summary>
        public bool IsNewDonor { get; set; }

        /// <summary>Gets or sets the donor type of an existing donor: 1 Individual, 2 Group (a new donor gives an individual donation).</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the existing donor (type 1) or the joined member of the group (type 2).</summary>
        public int? DonorId { get; set; }

        /// <summary>Gets or sets the group (type 2).</summary>
        public int? GroupId { get; set; }

        /// <summary>Gets or sets the first name of a new donor (required, at most 50).</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name of a new donor (required, at most 50).</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the e-mail of a new donor (required, valid, at most 50).</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the phone number of a new donor (required, 10 digits).</summary>
        public string? PhoneNumber { get; set; }

        /// <summary>Gets or sets a value indicating whether the donation is for the organisation (a category) instead of an event.</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the fund-raising event (event donation).</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the charitable category (organisation donation).</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the donation type: 1 Cash, 2 Gift, 3 Check.</summary>
        public int DonationTypeId { get; set; } = DonationLimits.DonationTypeCash;

        /// <summary>Gets or sets the cash or cheque amount, or the estimate of a free-text gift.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the free-text gift type (at most 100).</summary>
        public string? GiftType { get; set; }

        /// <summary>Gets or sets the free-text gift quantity (1 to 9,999).</summary>
        public int? GiftQuantity { get; set; }

        /// <summary>Gets or sets the item lines of a gift on an event with offered items (each with its item id, defect 4).</summary>
        public List<InKindLineDTO> Lines { get; set; } = [];

        /// <summary>Gets or sets the cheque number (1 to 20 digits).</summary>
        public string? ChequeNumber { get; set; }

        /// <summary>Gets or sets the account number (1 to 17 digits).</summary>
        public string? AccountNumber { get; set; }

        /// <summary>Gets or sets the cheque date (not before today, the legacy picker).</summary>
        public DateTime? ChequeDate { get; set; }

        /// <summary>Gets or sets the description (optional, at most 500).</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One item line of an in-kind gift: an offered item of the event, its quantity and its estimate.
    /// </summary>
    public class InKindLineDTO
    {
        /// <summary>Gets or sets the item (Donor.EventItem.ItemId).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the quantity given (1 to 9,999).</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the estimate of the line (0.00 to 99,999,999.99).</summary>
        public decimal EstimatedAmount { get; set; }
    }
}
