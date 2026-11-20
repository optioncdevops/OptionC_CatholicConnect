namespace CatholicConnect.Donor.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The money and gift totals shared by the Donor dashboard totals (Donor.usp_Dashboard_Manage ActionId 1, result set 1) and the Admin
    /// dashboard funds (ActionId 2, result set 1).
    /// </summary>
    public class DashboardAmountResult
    {
        /// <summary>Gets or sets the counted money from 1 January of the current year to today (gifts left out).</summary>
        public decimal YearToDateAmount { get; set; }

        /// <summary>Gets or sets the counted money of all time (gifts left out on the Donor dashboard).</summary>
        public decimal OverallAmount { get; set; }

        /// <summary>Gets or sets the number of gift items given, all time.</summary>
        public int GiftQuantity { get; set; }

        /// <summary>Gets or sets the estimated value of the gifts, all time.</summary>
        public decimal GiftAmount { get; set; }
    }

    /// <summary>
    /// The totals of the Donor dashboard (ActionId 1, result set 1): the amounts plus the active events and the open commitments.
    /// </summary>
    public class DonorDashboardTotalResult: DashboardAmountResult
    {
        /// <summary>Gets or sets the fund-raising events, Planning or Active, of the organisations where the donor has Donor access.</summary>
        public int ActiveEventCount { get; set; }

        /// <summary>Gets or sets the open commitments of the donor (the count of My Commitments).</summary>
        public int CommitmentCount { get; set; }
    }

    /// <summary>
    /// The event key and name shared by the event rows of the dashboards.
    /// </summary>
    public class DashboardEventResult
    {
        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name ("" when there is none).</summary>
        public string EventName { get; set; } = string.Empty;
    }

    /// <summary>
    /// An event row with its group: the base of the recent donations and the event invitations of the Donor dashboard.
    /// </summary>
    public class DashboardEventGroupResult: DashboardEventResult
    {
        /// <summary>Gets or sets the group (0 for an individual donation).</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name ("" when there is none).</summary>
        public string GroupName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One of the 10 newest counted donations of the Donor dashboard (ActionId 1, result set 2).
    /// </summary>
    public class DashboardDonationResult: DashboardEventGroupResult
    {
        /// <summary>Gets or sets 1 for an online donation, 2 for an in-hand donation.</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the donation (online) or the in-hand record.</summary>
        public int RecordId { get; set; }

        /// <summary>Gets or sets the gift or cheque line of an in-hand donation (0 otherwise).</summary>
        public int LineId { get; set; }

        /// <summary>Gets or sets a value indicating whether it is an organisation donation (no event).</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the organisation of the donation or of its event.</summary>
        public int? OrganizationId { get; set; }

        /// <summary>Gets or sets the organisation name ("" when unknown).</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets 0 unknown online, 1 cash, 2 gift, 3 cheque, 4 card, 5 eCheck.</summary>
        public int DonationTypeId { get; set; }

        /// <summary>Gets or sets "By CC", "By eCheck", "By Cash", "By Gift", "By Cheque" or "" when the online method is unknown.</summary>
        public string PaymentMethod { get; set; } = string.Empty;

        /// <summary>Gets or sets when the donation was made or received.</summary>
        public DateTime? DonatedOn { get; set; }

        /// <summary>Gets or sets the amount (the estimated value of a gift line).</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// One of the 5 newest events shared with the donor's groups (ActionId 1, result set 4).
    /// </summary>
    public class DashboardInvitationResult: DashboardEventGroupResult
    {
        /// <summary>Gets or sets the share.</summary>
        public int SharedId { get; set; }

        /// <summary>Gets or sets the sharer's name ("First Last"), or null when the account no longer exists.</summary>
        public string? InvitedBy { get; set; }

        /// <summary>Gets or sets when the event was shared, or null (legacy rows).</summary>
        public DateTime? SharedOn { get; set; }
    }

    /// <summary>
    /// The Donor dashboard of the signed-in donor (ActionId 1).
    /// </summary>
    public class DonorDashboardResult
    {
        /// <summary>Gets or sets the totals (result set 1).</summary>
        public DonorDashboardTotalResult Totals { get; set; } = new();

        /// <summary>Gets or sets the 10 newest counted donations (result set 2).</summary>
        public List<DashboardDonationResult> RecentDonations { get; set; } = [];

        /// <summary>Gets or sets the 10 newest commitments, the rows of My Commitments (result set 3).</summary>
        public List<CommitmentResult> RecentCommitments { get; set; } = [];

        /// <summary>Gets or sets the 5 newest events shared with the donor's groups (result set 4).</summary>
        public List<DashboardInvitationResult> EventInvitations { get; set; } = [];
    }

    /// <summary>
    /// The counts of the Admin dashboard (ActionId 2, result set 2).
    /// </summary>
    public class AdminDashboardCountResult
    {
        /// <summary>Gets or sets the donors who joined this year and are not deleted.</summary>
        public int DonorsYearToDate { get; set; }

        /// <summary>Gets or sets the donors who are not deleted.</summary>
        public int DonorsOverall { get; set; }

        /// <summary>Gets or sets the retention of the donors who joined this year, in percent (one decimal).</summary>
        public decimal RetentionYearToDate { get; set; }

        /// <summary>Gets or sets the retention of all donors, in percent (one decimal).</summary>
        public decimal RetentionOverall { get; set; }

        /// <summary>Gets or sets the fund-raising events started this year and already ended.</summary>
        public int EventsYearToDate { get; set; }

        /// <summary>Gets or sets the fund-raising, not-deleted events.</summary>
        public int EventsOverall { get; set; }

        /// <summary>Gets or sets the days left on the organisation's Donor licence (negative = ended), or null without an end date.</summary>
        public int? LicenceDaysLeft { get; set; }
    }

    /// <summary>
    /// An event with its goal and raised amount: the next event, the upcoming events and the target-exceeded events of the Admin dashboard
    /// (ActionId 2, result sets 3, 4 and 6).
    /// </summary>
    public class DashboardEventAmountResult: DashboardEventResult
    {
        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the fund-raising goal.</summary>
        public decimal TargetAmount { get; set; }

        /// <summary>Gets or sets the raised amount (Donor.fn_OrganizationDonation).</summary>
        public decimal RaisedAmount { get; set; }
    }

    /// <summary>
    /// One of the top donors of the Admin dashboard (ActionId 2, result set 5).
    /// </summary>
    public class DashboardTopDonorResult
    {
        /// <summary>Gets or sets the donor (dbo.UserDetails.UserId).</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the donor name ("Last, First").</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number ("" when none).</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the estimated value of the donor's gifts.</summary>
        public decimal EstimatedGiftsValue { get; set; }

        /// <summary>Gets or sets the money the donor gave.</summary>
        public decimal FundsRaised { get; set; }
    }

    /// <summary>
    /// One point of the Admin dashboard chart (ActionId 2, result set 7): an event and a month with the raised amount cumulative from 1 January.
    /// </summary>
    public class DashboardChartResult: DashboardEventResult
    {
        /// <summary>Gets or sets the month (1 to the current month).</summary>
        public int MonthNumber { get; set; }

        /// <summary>Gets or sets the raised amount cumulative from 1 January to the end of the month.</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// The Admin dashboard of the token's organisation (ActionId 2).
    /// </summary>
    public class AdminDashboardResult
    {
        /// <summary>Gets or sets the funds (result set 1).</summary>
        public DashboardAmountResult Funds { get; set; } = new();

        /// <summary>Gets or sets the counts (result set 2).</summary>
        public AdminDashboardCountResult Counts { get; set; } = new();

        /// <summary>Gets or sets the next event, or null when none (result set 3).</summary>
        public DashboardEventAmountResult? NextEvent { get; set; }

        /// <summary>Gets or sets the upcoming events, at most 6 (result set 4).</summary>
        public List<DashboardEventAmountResult> UpcomingEvents { get; set; } = [];

        /// <summary>Gets or sets the top donors, at most 6 (result set 5).</summary>
        public List<DashboardTopDonorResult> TopDonors { get; set; } = [];

        /// <summary>Gets or sets the events raised above their goal, at most 4 (result set 6).</summary>
        public List<DashboardEventAmountResult> TargetExceeded { get; set; } = [];

        /// <summary>Gets or sets the chart points, one per event and month (result set 7).</summary>
        public List<DashboardChartResult> Chart { get; set; } = [];
    }

    /// <summary>
    /// The Super Admin counters (ActionId 3).
    /// </summary>
    public class SuperAdminDashboardResult
    {
        /// <summary>Gets or sets every organisation.</summary>
        public int OverallCount { get; set; }

        /// <summary>Gets or sets the organisations created this calendar year.</summary>
        public int YearToDateCount { get; set; }
    }

    /// <summary>
    /// One unread group invitation of the donor's notification bell (ActionId 4, result set 1).
    /// </summary>
    public class DashboardNotificationRowResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the donor was invited, or null (legacy rows).</summary>
        public DateTime? InvitedOn { get; set; }
    }

    /// <summary>
    /// The donor's notification bell (ActionId 4): the 20 newest unread group invitations and the count of all of them.
    /// </summary>
    public class DashboardNotificationResult
    {
        /// <summary>Gets or sets the 20 newest unread group invitations (result set 1).</summary>
        public List<DashboardNotificationRowResult> Items { get; set; } = [];

        /// <summary>Gets or sets the count of every unread group invitation (result set 2).</summary>
        public int TotalCount { get; set; }
    }
}
