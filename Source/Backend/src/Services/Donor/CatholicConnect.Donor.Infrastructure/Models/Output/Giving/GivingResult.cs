namespace CatholicConnect.Donor.Infrastructure.Models.Output.Giving
{
    /// <summary>
    /// The header of the Make Donation form (Donor.usp_Giving_Manage ActionId 4, result set 2): the event of an event donation, or only the
    /// organisation of an organisation donation (EventId 0, the event fields empty; legacy IsShowEvent = 0).
    /// </summary>
    public class DonationFormHeaderResult
    {
        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name ("" for an organisation donation).</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the organisation given to (the event's organisation, or the donated one).</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date of the event.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the end date of the event.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the start time of the event.</summary>
        public TimeSpan? StartTime { get; set; }

        /// <summary>Gets or sets the end time of the event.</summary>
        public TimeSpan? EndTime { get; set; }

        /// <summary>Gets or sets the location of the event.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets the description of the event.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the shown status of the event (1 Planning, 2 Active, 3 Completed, 4 Suspended), or null for an organisation.</summary>
        public int? StatusId { get; set; }

        /// <summary>Gets or sets a value indicating whether the event offers in-kind items (the In Kind option of the page opens the pledge form).</summary>
        public bool HasItems { get; set; }

        /// <summary>Gets or sets a value indicating whether this is an organisation donation (always one-time, with a category).</summary>
        public bool IsOrganizationDonation { get; set; }
    }

    /// <summary>
    /// The Make Donation form (ActionId 4): the header, whether the organisation can take the payment (IPaymentGateway.CanPay, set by the
    /// service), the caller's joined groups (Pay As Group) and the categories of an organisation donation. The provider set-up stays on the
    /// server.
    /// </summary>
    public class DonationFormResult
    {
        /// <summary>Gets or sets the header.</summary>
        public DonationFormHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether the payment can be taken (Pay is enabled).</summary>
        public bool CanPay { get; set; }

        /// <summary>Gets or sets the caller's joined groups, by name.</summary>
        public List<PledgeFormGroupResult> Groups { get; set; } = [];

        /// <summary>Gets or sets the categories of an organisation donation (the organisation's and the global one), by name; empty for an event.</summary>
        public List<CategoryPickerResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the provider set-up of the organisation and the donor (read by IPaymentGateway.CanPay; never sent to the browser).</summary>
        [JsonIgnore]
        public PaymentSetupResult Setup { get; set; } = new();
    }

    /// <summary>
    /// The answer of a Make Donation save: the outcome of Donor.usp_Giving_Manage ActionId 1 (Outcome, DonationId, ScheduleId,
    /// InstalmentCount, OrganizationId) and, for a one-time donation, the payment status, reference and reason after the gateway's answer.
    /// </summary>
    public class GivingSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the one-time donation, or the first instalment of a schedule.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the schedule (dbo.RecurringTransactions.RecurringTransactionId; 0 for a one-time donation).</summary>
        public int ScheduleId { get; set; }

        /// <summary>Gets or sets the number of donation rows created (1, or the instalments of a schedule).</summary>
        public int InstalmentCount { get; set; }

        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the payment status of the donation (7 Pending for the instalments of a schedule).</summary>
        public int PaymentStatusId { get; set; } = PaymentLimits.StatusPending;

        /// <summary>Gets or sets the provider's reference of a one-time donation, or null.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets the provider's reason of a rejected one-time donation, or null.</summary>
        public string? FailedReason { get; set; }

        /// <summary>Gets or sets the provider's page the donor confirms the payment on, or null (the stub never redirects).</summary>
        public string? RedirectUrl { get; set; }
    }

    /// <summary>
    /// The values of a schedule or money pledge opened for edit (Donor.usp_Giving_Manage ActionId 5, result set 6): what Make Donation fills its
    /// form with in edit mode.
    /// </summary>
    public class ScheduleValuesResult
    {
        /// <summary>Gets or sets the schedule (0 for a legacy money pledge without one).</summary>
        public int ScheduleId { get; set; }

        /// <summary>Gets or sets the money pledge (its open Donor.Donations row), or 0 for a recurring schedule.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets a value indicating whether this is a money pledge (frequency 2): only a money pledge may become One Time (Immediate) and be paid now.</summary>
        public bool IsMoneyPledge { get; set; }

        /// <summary>Gets or sets the frequency: 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually.</summary>
        public int DonationFrequency { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the date of a one-time scheduled donation (frequency 2), else null.</summary>
        public DateTime? TransactionOn { get; set; }

        /// <summary>Gets or sets the first day of a recurring donation (frequencies 3 to 5), else null.</summary>
        public DateTime? EffectiveFrom { get; set; }

        /// <summary>Gets or sets the last day of a recurring donation (frequencies 3 to 5), else null.</summary>
        public DateTime? AuthorizedUntil { get; set; }

        /// <summary>Gets or sets the weekdays of a weekly donation (seven characters, Monday first), else null.</summary>
        public string? RecurringDays { get; set; }

        /// <summary>Gets or sets the day of month of a monthly or annual donation, else null.</summary>
        public int? RecurringDate { get; set; }

        /// <summary>Gets or sets Pay As: 1 Individual, 2 Group.</summary>
        public int DonorTypeId { get; set; }

        /// <summary>Gets or sets the group of a group donation, else null.</summary>
        public int? GroupId { get; set; }

        /// <summary>Gets or sets the prayer intention ("" when none).</summary>
        public string PrayerIntention { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the schedule is stopped.</summary>
        public bool IsStopped { get; set; }
    }

    /// <summary>
    /// Make Donation in edit mode (ActionId 5): the form of the record's event or organisation (header, CanPay, joined groups, categories),
    /// whether it can still be changed, and its values.
    /// </summary>
    public class ScheduleFormResult: DonationFormResult
    {
        /// <summary>Gets or sets a value indicating whether the record can still be changed (not stopped; a money pledge still open).</summary>
        public bool IsEditable { get; set; }

        /// <summary>Gets or sets the values of the record.</summary>
        public ScheduleValuesResult Schedule { get; set; } = new();
    }

    /// <summary>
    /// The first result set of ActionId 5: whether the record is the caller's and whether it can still be changed.
    /// </summary>
    public class ScheduleFoundResult
    {
        /// <summary>Gets or sets a value indicating whether the schedule or pledge is the caller's.</summary>
        public bool Found { get; set; }

        /// <summary>Gets or sets a value indicating whether it can still be changed.</summary>
        public bool IsEditable { get; set; }
    }

    /// <summary>
    /// The event and organisation columns every My Giving and Failed Donations row shows.
    /// </summary>
    public class GivingEventBaseResult
    {
        /// <summary>Gets or sets the event (0 for an organisation donation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name ("" for an organisation donation).</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the organisation given to.</summary>
        public string OrganizationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of My Giving, Single Transaction (ActionId 6): an online one-time donation, an in-hand cash donation, gift line or cheque of the
    /// caller or of his groups, with its type, its status (Donor.PaymentStatus) and its amount.
    /// </summary>
    public class SingleGivingResult: GivingEventBaseResult
    {
        /// <summary>Gets or sets the source: 1 online, 2 in hand.</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the donation (online) or the in-hand header.</summary>
        public int RecordId { get; set; }

        /// <summary>Gets or sets the gift line or the cheque of an in-hand row, else 0.</summary>
        public int LineId { get; set; }

        /// <summary>Gets or sets a value indicating whether this is an organisation donation.</summary>
        public bool IsOrgDonation { get; set; }

        /// <summary>Gets or sets the category of an organisation donation ("" otherwise).</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the group of a group donation, else 0.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name ("" for an individual donation).</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the donation date.</summary>
        public DateTime? DonatedOn { get; set; }

        /// <summary>Gets or sets the donation type: 1 cash, 2 gift, 3 check, 4 credit card, 5 eCheck, 0 another online method.</summary>
        public int DonationTypeId { get; set; }

        /// <summary>Gets or sets the type text ("By Cash", "By Gift", "By Check", "By CC", "By eCheck", "Online").</summary>
        public string DonationTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a gift is an in-kind item of the event.</summary>
        public bool IsInKind { get; set; }

        /// <summary>Gets or sets the item or gift type of a gift ("" otherwise).</summary>
        public string GiftName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of gifts of a gift line, else null.</summary>
        public int? Quantity { get; set; }

        /// <summary>Gets or sets the cheque number of a cheque ("" otherwise).</summary>
        public string ChequeNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the status (online: the stored status; cash and gifts 3; cheque 1 submitted, 3 approved, 2 rejected).</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the status text of Donor.PaymentStatus.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the filter status: 1 Processing, 2 Funded, 3 Cancelled.</summary>
        public int StatusGroupId { get; set; }

        /// <summary>Gets or sets the amount (a gift: its estimate).</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// One instalment of a schedule in My Giving, Recurring Transaction (ActionId 7, result set 3), funded ones included (legacy defect 13).
    /// </summary>
    public class InstalmentResult
    {
        /// <summary>Gets or sets the schedule the instalment belongs to.</summary>
        public int ScheduleId { get; set; }

        /// <summary>Gets or sets the instalment (Donor.Donations.DonationId).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the instalment date.</summary>
        public DateTime? TransactionOn { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the payment status (Donor.PaymentStatus).</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the status text.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider's reason of a rejected instalment, or null.</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// One schedule of My Giving, Recurring Transaction (ActionId 7): the schedule, its state and every instalment.
    /// </summary>
    public class RecurringGivingResult: GivingEventBaseResult
    {
        /// <summary>Gets or sets the schedule.</summary>
        public int ScheduleId { get; set; }

        /// <summary>Gets or sets Pay As: 1 Individual, 2 Group.</summary>
        public int DonorTypeId { get; set; }

        /// <summary>Gets or sets the group of a group schedule, else 0.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name ("" for an individual schedule).</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the frequency: 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually.</summary>
        public int DonationFrequency { get; set; }

        /// <summary>Gets or sets the amount of each instalment.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the first day.</summary>
        public DateTime? EffectiveFrom { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime? AuthorizedUntil { get; set; }

        /// <summary>Gets or sets a value indicating whether the schedule is stopped.</summary>
        public bool IsStopped { get; set; }

        /// <summary>Gets or sets Stop On of a stopped schedule, else null.</summary>
        public DateTime? StoppedOn { get; set; }

        /// <summary>Gets or sets the comment of a stopped schedule ("" when none).</summary>
        public string StopComment { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the schedule is active (not stopped, an open instalment from today).</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of instalments.</summary>
        public int InstalmentCount { get; set; }

        /// <summary>Gets or sets the number of funded instalments.</summary>
        public int PaidCount { get; set; }

        /// <summary>Gets or sets the date of the next open instalment, or null.</summary>
        public DateTime? NextInstalmentOn { get; set; }

        /// <summary>Gets or sets the instalments, by date.</summary>
        public List<InstalmentResult> Instalments { get; set; } = [];
    }

    /// <summary>
    /// One row of Failed Donations (ActionId 8): a rejected online donation of the caller (reference, reason, date) or a rejected in-hand cheque
    /// (cheque number and date, reason).
    /// </summary>
    public class FailedDonationResult: GivingEventBaseResult
    {
        /// <summary>Gets or sets the donation (online) or the cheque (in hand).</summary>
        public int RecordId { get; set; }

        /// <summary>Gets or sets the category of an organisation donation ("" otherwise).</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider's reference of an online donation ("" for a cheque).</summary>
        public string ReferenceId { get; set; } = string.Empty;

        /// <summary>Gets or sets the cheque number ("" for an online donation).</summary>
        public string ChequeNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the cheque date, or null.</summary>
        public DateTime? ChequeDate { get; set; }

        /// <summary>Gets or sets the reason of the rejection.</summary>
        public string FailedReason { get; set; } = string.Empty;

        /// <summary>Gets or sets when it failed (online) or was submitted (cheque).</summary>
        public DateTime? FailedOn { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }
    }
}
