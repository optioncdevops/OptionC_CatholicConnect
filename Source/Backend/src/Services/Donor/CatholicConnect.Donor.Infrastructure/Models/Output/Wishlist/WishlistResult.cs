namespace CatholicConnect.Donor.Infrastructure.Models.Output.Wishlist
{
    /// <summary>
    /// The answer of a wishlist add or remove (Donor.usp_Wishlist_Manage ActionIds 1 and 2): the outcome, the row and its event.
    /// </summary>
    public class WishlistSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the wishlist row added, restored or removed (0 when nothing was done).</summary>
        public int WishlistId { get; set; }

        /// <summary>Gets or sets the event of the row.</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// One row of My Wishlist (ActionId 3): the event, its organisation, Goal and Raised, and whether it can be paid now (set by the service).
    /// </summary>
    public class WishlistItemResult
    {
        /// <summary>Gets or sets the wishlist row.</summary>
        public int WishlistId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the event description ("" when none).</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the event's organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the organisation name ("" when the organisation no longer exists).</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets Goal: the event's target amount.</summary>
        public decimal GoalAmount { get; set; }

        /// <summary>Gets or sets Raised: the counted donations of the event (Donor.fn_OrganizationDonation: paid online, cash, gift estimates, approved cheques).</summary>
        public decimal RaisedAmount { get; set; }

        /// <summary>Gets or sets a value indicating whether the row can be paid: the event is available and IPaymentGateway.CanPay answers true (set by the service).</summary>
        public bool CanPay { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is still fund-raising, not deleted and of one of the caller's organisations (read by the service only).</summary>
        [JsonIgnore]
        public bool IsAvailable { get; set; }

        /// <summary>Gets or sets the provider's id of the event's organisation, or null (read by IPaymentGateway.CanPay; never sent to the browser).</summary>
        [JsonIgnore]
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the provider's id of the caller's account, or null (read by IPaymentGateway.CanPay; never sent to the browser).</summary>
        [JsonIgnore]
        public int? ProviderUserId { get; set; }
    }

    /// <summary>
    /// A page of My Wishlist with the caller's joined groups (Donate As Group).
    /// </summary>
    public class WishlistPagedResult: PagedResult<WishlistItemResult>
    {
        /// <summary>Gets or sets the caller's joined groups, by name.</summary>
        public List<PledgeFormGroupResult> Groups { get; set; } = [];
    }

    /// <summary>
    /// The number of listed wishlist rows of the caller (ActionId 4; legacy check-wishlist-exists).
    /// </summary>
    public class WishlistCountResult
    {
        /// <summary>Gets or sets the number of listed rows.</summary>
        public int WishlistCount { get; set; }
    }

    /// <summary>
    /// One row of the Payment Statement Summary of a wishlist payment: the event, the amount, the payment status and its details.
    /// </summary>
    public class WishlistPaymentRowResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount charged (the amount the donor typed, not the provider's).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the one-time donation saved for the row (0 when it was not saved).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the payment status (Donor.PaymentStatus: 3 Funded, 2 Rejected, 7 Pending when the payment did not start).</summary>
        public int PaymentStatusId { get; set; } = PaymentLimits.StatusPending;

        /// <summary>Gets or sets the provider's reference, or null.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets Payment Details: the API's text of the outcome, or the provider's reason of a rejection.</summary>
        public string PaymentDetails { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of a wishlist payment: one summary row per row paid, in the order sent, and the total of the amounts.
    /// </summary>
    public class WishlistPayResult
    {
        /// <summary>Gets or sets the summary rows.</summary>
        public List<WishlistPaymentRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the sum of the amounts of the rows.</summary>
        public decimal TotalAmount { get; set; }
    }
}
