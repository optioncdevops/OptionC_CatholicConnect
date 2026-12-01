namespace CatholicConnect.Donor.Infrastructure.Models.Input.Giving
{
    /// <summary>
    /// What a Make Donation names: exactly one of an event (an event donation) and an organisation (an organisation donation). The query of the
    /// form. The donor is the token's user, never a field.
    /// </summary>
    public class DonationTargetDTO
    {
        /// <summary>Gets or sets the event of an event donation (a fund-raising, not-deleted event of one of the caller's organisations).</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the organisation of an organisation donation (one of the caller's organisations).</summary>
        public int? OrganizationId { get; set; }
    }

    /// <summary>
    /// The values a donor types on Make Donation, shared by a new donation (DonationSaveDTO) and the edit of a schedule or a money pledge (the
    /// body of UpdateSchedule): Pay As (individual or one of the caller's joined groups), the amount, the frequency with its date fields and the
    /// prayer intention. No provider id, no donor id and no return address come from the browser (legacy defect 4).
    /// </summary>
    public class DonationValuesDTO
    {
        /// <summary>Gets or sets Pay As: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the group of a group donation (one of the caller's joined groups); ignored for an individual donation.</summary>
        public int? GroupId { get; set; }

        /// <summary>Gets or sets the amount (1.00 to 999,999.99, two decimals).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the frequency: 1 One Time (Immediate, default), 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually.</summary>
        public int DonationFrequency { get; set; } = GivingLimits.FrequencyOneTime;

        /// <summary>Gets or sets the date of a scheduled one-time donation (frequency 2; not before today).</summary>
        public DateTime? TransactionOn { get; set; }

        /// <summary>Gets or sets the first day of a recurring donation (frequencies 3 to 5; not before today).</summary>
        public DateTime? EffectiveFrom { get; set; }

        /// <summary>Gets or sets the last day of a recurring donation (frequencies 3 to 5; at least 6 days, 1 month or 1 year after Effective From, at most 5 years).</summary>
        public DateTime? AuthorizedUntil { get; set; }

        /// <summary>Gets or sets the weekdays of a weekly donation: seven characters '0' or '1', Monday first, at least one '1'.</summary>
        public string? RecurringDays { get; set; }

        /// <summary>Gets or sets Choose Date of a monthly or annual donation: the day of month, 1 to 28.</summary>
        public int? RecurringDate { get; set; }

        /// <summary>Gets or sets the prayer intention (at most 200 characters; empty = none).</summary>
        public string? PrayerIntention { get; set; }

        /// <summary>Gets or sets the payment method (contract v3): required for a new donation and for a money pledge paid now; a saved method or a new card / bank account; null when not sent (refused by the validator with the catalog message where it is required).</summary>
        public PaymentChoiceDTO? Payment { get; set; }
    }

    /// <summary>
    /// Input DTO of a Make Donation save (legacy save-donation-details): the target (exactly one of an event and an organisation), the category
    /// of an organisation donation and the values of DonationValuesDTO.
    /// </summary>
    public class DonationSaveDTO: DonationValuesDTO
    {
        /// <summary>Gets or sets the event of an event donation (a fund-raising, not-deleted event of one of the caller's organisations).</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the organisation of an organisation donation (one of the caller's organisations).</summary>
        public int? OrganizationId { get; set; }

        /// <summary>Gets or sets the category of an organisation donation (the organisation's or the global one); ignored for an event donation.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// The record a schedule edit names (legacy /donation?TransactionId=, which carried a schedule id from My Giving and a donation id from My
    /// Commitments, defect 11): exactly one of a schedule (dbo.RecurringTransactions) and a money pledge (its Donor.Donations row). Both must be
    /// the caller's; the procedure checks it.
    /// </summary>
    public class ScheduleKeyDTO
    {
        /// <summary>Gets or sets the schedule (My Giving, Recurring Transaction).</summary>
        public int? ScheduleId { get; set; }

        /// <summary>Gets or sets the money pledge (My Commitments: an unpaid one-time scheduled donation).</summary>
        public int? DonationId { get; set; }
    }

    /// <summary>
    /// Input DTO of Stop Recurring (legacy stop-recurring, a GET with any schedule id): the caller's schedule, Stop On (not before today) and the
    /// comment (at most 200 characters).
    /// </summary>
    public class ScheduleStopDTO
    {
        /// <summary>Gets or sets the schedule to stop.</summary>
        public int ScheduleId { get; set; }

        /// <summary>Gets or sets the first day whose open instalments are cancelled (not before today).</summary>
        public DateTime? StopOn { get; set; }

        /// <summary>Gets or sets the reason (at most 200 characters; empty = none).</summary>
        public string? Comments { get; set; }
    }

    /// <summary>
    /// The paging, sort and search of the My Giving lists with Donor Type: 1 Individual (the caller's own donations), 2 Group (the donations of
    /// the caller's joined groups).
    /// </summary>
    public class GivingQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;
    }

    /// <summary>
    /// Query DTO of My Giving, Single Transaction: the filters of the legacy page. Search is a prefix of the event or organisation name; sort
    /// date (default, newest first), event, organization, type, status, amount.
    /// </summary>
    public class SingleGivingQueryDTO: GivingQueryDTO
    {
        /// <summary>Gets or sets Is Online Donation: true online only, false in hand only, empty all.</summary>
        public bool? IsOnline { get; set; }

        /// <summary>Gets or sets the donation type: 1 cash, 2 gift, 3 check, 4 credit card, 5 eCheck; empty all.</summary>
        public int? DonationTypeId { get; set; }

        /// <summary>Gets or sets the status: 1 Processing, 2 Funded, 3 Cancelled; empty all.</summary>
        public int? StatusGroupId { get; set; }
    }

    /// <summary>
    /// Query DTO of My Giving, Recurring Transaction: active (not stopped, an open instalment from today) or inactive (stopped or finished)
    /// schedules. Search is a prefix of the event name; sort from (default, newest first), event, until, amount, frequency.
    /// </summary>
    public class RecurringGivingQueryDTO: GivingQueryDTO
    {
        /// <summary>Gets or sets a value indicating whether the active (true, default) or the inactive (false) schedules are listed.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Query DTO of Failed Donations: the tab (1 Online Donations, 2 In-Hand Checks), paging and sort (date, the default, newest first; event;
    /// amount). Search is a prefix of the event or organisation name.
    /// </summary>
    public class FailedDonationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the tab: 1 Online Donations (default), 2 In-Hand Checks.</summary>
        public int ListKind { get; set; } = GivingLimits.FailedListOnline;
    }
}
