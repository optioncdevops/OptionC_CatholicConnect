namespace CatholicConnect.Donor.Infrastructure.Models.Output.EventDonor
{
    /// <summary>
    /// The columns every donor-side view of an event shows (Donor.usp_EventDonor_Manage ActionIds 1 and 2): the event, its organisation, the
    /// dates, the shown status, Goal and Raised, the share switch, whether it is in the caller's wishlist and that row's id (048, 049), whether it can
    /// be paid (set by the service) and the payment check data (never sent to the browser).
    /// </summary>
    public class DonorEventBaseResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the event description ("" when none).</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the event's organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the organisation name (Posted By; "" when the organisation no longer exists).</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the shown status: 1 Planning, 2 Active, 3 Completed (an Active event past its end date), 4 Suspended (Admin details only).</summary>
        public int StatusId { get; set; }

        /// <summary>Gets or sets Goal: the event's target amount.</summary>
        public decimal GoalAmount { get; set; }

        /// <summary>Gets or sets Raised (Donor.fn_OrganizationDonation rows of the event), or null when the event's Show Raised Amount is off.</summary>
        public decimal? RaisedAmount { get; set; }

        /// <summary>Gets or sets a value indicating whether Raised and its percentage are shown (Event Settings; no settings row = shown).</summary>
        public bool IsRaisedShown { get; set; }

        /// <summary>Gets or sets a value indicating whether the event may be shared on Facebook, Twitter and by e-mail (group sharing is always offered).</summary>
        public bool IsGlobalShare { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is in the caller's wishlist (a listed Donor.MyWishlist row of the token's user, the rows Wishlist/Add answers "Already Added To Wishlist." for); always false for an Admin.</summary>
        public bool IsInWishlist { get; set; }

        /// <summary>Gets or sets the id of that listed Donor.MyWishlist row (the one Wishlist/Add answers for; read by Wishlist/Remove), or 0 when the event is not in the caller's wishlist; always 0 for an Admin.</summary>
        public int WishlistId { get; set; }

        /// <summary>Gets or sets a value indicating whether Donate is offered: IPaymentGateway.CanPay answers true for the event's organisation (set by the service).</summary>
        public bool CanPay { get; set; }

        /// <summary>Gets or sets the provider's id of the event's organisation, or null (read by IPaymentGateway.CanPay; never sent to the browser).</summary>
        [JsonIgnore]
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the provider's id of the caller's account, or null (read by IPaymentGateway.CanPay; never sent to the browser).</summary>
        [JsonIgnore]
        public int? ProviderUserId { get; set; }
    }

    /// <summary>
    /// One event card of the donor event list (ActionId 1): the base columns (IsInWishlist and WishlistId since script 049) and the first image.
    /// </summary>
    public class DonorEventCardResult: DonorEventBaseResult
    {
        /// <summary>Gets or sets the first image of the event (by order), or null when it has none.</summary>
        public int? FirstImageId { get; set; }

        /// <summary>Gets or sets the number of images of the event.</summary>
        public int ImageCount { get; set; }
    }

    /// <summary>
    /// The event details of a donor or a read-only Admin (ActionId 2): the base columns, the times and location, No of Donors Donated, the real
    /// Invited By / Group / Date (legacy hard-coded values, defect 15) and the images (IsInWishlist, script 048, and WishlistId, script 049, are in the base).
    /// </summary>
    public class DonorEventDetailResult: DonorEventBaseResult
    {
        /// <summary>Gets or sets the start time, or null.</summary>
        public TimeSpan? StartTime { get; set; }

        /// <summary>Gets or sets the end time, or null.</summary>
        public TimeSpan? EndTime { get; set; }

        /// <summary>Gets or sets the location ("" when none).</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event raises funds (always true for a donor).</summary>
        public bool IsFundRaising { get; set; }

        /// <summary>Gets or sets No of Donors Donated: the distinct donors of the counted donations of the event.</summary>
        public int DonorCount { get; set; }

        /// <summary>Gets or sets the name of the person who invited the caller (his referral of the event, else the sharer of a group share), or null.</summary>
        public string? InvitedByName { get; set; }

        /// <summary>Gets or sets the name of the caller's joined group the event was shared in, or null.</summary>
        public string? InvitedGroupName { get; set; }

        /// <summary>Gets or sets the date of the invitation, or null.</summary>
        public DateTime? InvitedOn { get; set; }

        /// <summary>Gets or sets the images of the event, by order.</summary>
        public List<DonorEventImageResult> Images { get; set; } = [];
    }

    /// <summary>
    /// One image of an event (ActionId 2, result set 2); the file is read through EventDonor/GetImage.
    /// </summary>
    public class DonorEventImageResult
    {
        /// <summary>Gets or sets the image.</summary>
        public int EventImageId { get; set; }

        /// <summary>Gets or sets the display order.</summary>
        public int SortOrder { get; set; }
    }
}
