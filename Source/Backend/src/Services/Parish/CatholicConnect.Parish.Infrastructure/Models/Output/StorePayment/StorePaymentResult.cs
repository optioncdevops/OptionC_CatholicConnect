namespace CatholicConnect.Parish.Infrastructure.Models.Output.StorePayment
{
    /// <summary>
    /// The refusals of the online payment procedures (Parish.usp_StorePayment_Manage and the order, delivery and sale procedures of scripts 595 to 597) in addition to the codes of
    /// <see cref="StoreSaveStatus"/>, <see cref="StoreSaleStatus"/> and <see cref="StoreOrderRefusal"/>: 0 not found, -11 out of range, -13 reason required, -29 key reused, -30 a
    /// reference looks like a card number and -36 status not valid keep their meaning. The values are fixed once stored in the procedures.
    /// </summary>
    public enum StorePaymentRefusal
    {
        /// <summary>The payment provider is not available: the start failed (-53; answered 503).</summary>
        ProviderUnavailable = -53,

        /// <summary>The refund method is not allowed for a sale paid online (-52).</summary>
        RefundMethodNotAllowed = -52,

        /// <summary>The refund is above what is left of the payment (-51).</summary>
        RefundTooHigh = -51,

        /// <summary>The amount of the callback or the return is not the stored amount (-50).</summary>
        AmountMismatch = -50,

        /// <summary>The order is not awaiting payment, is expired, or a payment is being confirmed (-49).</summary>
        NotAwaitingPayment = -49,

        /// <summary>The order is not paid or awaits payment (-48).</summary>
        NotPaid = -48,

        /// <summary>Online payment is not enabled or the parish cannot take payment (-47).</summary>
        NotEnabled = -47
    }

    /// <summary>
    /// The payment settings and the account status of the parish (ActionId 1). The merchant key is never part of it.
    /// </summary>
    public class StorePaymentSettingResult
    {
        /// <summary>Gets or sets a value indicating whether online payment is on.</summary>
        public bool OnlinePaymentEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether pay at pickup is allowed.</summary>
        public bool AllowPayAtPickup { get; set; }

        /// <summary>Gets or sets the minutes an unpaid online order is held.</summary>
        public int PaymentHoldMinutes { get; set; }

        /// <summary>Gets or sets the time the settings were last saved (UTC), or null when never.</summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish has a merchant account.</summary>
        public bool HasAccount { get; set; }

        /// <summary>Gets or sets the organisation id at the provider, or null.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether a merchant key is saved (the key itself is never answered).</summary>
        public bool HasKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the provider activated the account.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets the time of the last settings push of the provider (UTC), or null.</summary>
        public DateTime? LastSettingsPushAt { get; set; }

        /// <summary>Gets or sets a value indicating whether members can pay online now.</summary>
        public bool CanPay { get; set; }

        /// <summary>Gets or sets a value indicating whether the merchant account is ready to take payments (active, both keys saved and a method on), the rule that decides whether online payment can be turned on.</summary>
        public bool AccountReady { get; set; }
    }

    /// <summary>
    /// The MattMoney settings of the parish for its Admin (Parish.usp_StorePaymentAccount_Manage ActionId 2); never a key.
    /// </summary>
    public class StorePaymentAccountResult
    {
        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets MattMoney's organisation id, or null when none is saved.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether an Organization Key is saved (the key itself is never answered).</summary>
        public bool HasOrgKey { get; set; }

        /// <summary>Gets or sets a value indicating whether an Application Key is saved (the key itself is never answered).</summary>
        public bool HasAppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the account takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the account takes bank accounts (eCheck).</summary>
        public bool IsAchEnabled { get; set; }

        /// <summary>Gets or sets the time the settings were last saved (UTC), or null when never.</summary>
        public DateTime? SettingsUpdatedOn { get; set; }
    }

    /// <summary>
    /// The outcome of saving the MattMoney settings (Parish.usp_StorePaymentAccount_Manage ActionId 3): the result (1 saved, 0 unknown parish, -11 invalid, -61 the MattMoney id belongs to another parish),
    /// whether the two keys are saved and whether members can now pay (both keys and a method).
    /// </summary>
    public class StorePaymentAccountOutcomeResult: StoreOutcomeResult
    {
        /// <summary>The result code of a MattMoney id that belongs to another parish.</summary>
        public const int ProviderIdTakenResult = -61;

        /// <summary>Gets or sets a value indicating whether an Organization Key is saved.</summary>
        public bool HasOrgKey { get; set; }

        /// <summary>Gets or sets a value indicating whether an Application Key is saved.</summary>
        public bool HasAppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is ready to take payments (both keys and a method).</summary>
        public bool CanPay { get; set; }
    }

    /// <summary>
    /// The outcome of starting an attempt (ActionId 4). Everything but <see cref="StoreOutcomeResult.Result"/> and <see cref="Replayed"/> is null unless the result is 1. The merchant
    /// key and the payer's contact values are for the service only: they are never serialised to a client.
    /// </summary>
    public class StorePaymentAttemptResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the attempt, which is the PaymentId at the provider.</summary>
        public int? AttemptId { get; set; }

        /// <summary>Gets or sets the payment number (PA-000001).</summary>
        public string? PaymentNumber { get; set; }

        /// <summary>Gets or sets the order.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the order number.</summary>
        public string? OrderNumber { get; set; }

        /// <summary>Gets or sets the amount to charge: the stored order total.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the attempt status.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the key had already been used (the same attempt is answered).</summary>
        public bool Replayed { get; set; }

        /// <summary>Gets or sets the time the hosted page stops working (UTC), or null.</summary>
        public DateTime? PageExpiresAt { get; set; }

        /// <summary>Gets or sets the organisation id at the provider, or null.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the decrypted merchant key (a secret: for the gateway call only, never serialised).</summary>
        [JsonIgnore]
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the first name of the member (sent to the provider, never serialised).</summary>
        [JsonIgnore]
        public string? MemberFirstName { get; set; }

        /// <summary>Gets or sets the last name of the member (sent to the provider, never serialised).</summary>
        [JsonIgnore]
        public string? MemberLastName { get; set; }

        /// <summary>Gets or sets the e-mail address of the member (sent to the provider, never serialised or stored).</summary>
        [JsonIgnore]
        public string? MemberEmail { get; set; }
    }

    /// <summary>
    /// The outcome of recording the answer of the provider to a start (ActionId 5).
    /// </summary>
    public class StorePaymentRecordResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the attempt, or null.</summary>
        public int? AttemptId { get; set; }

        /// <summary>Gets or sets the attempt status after the call, or null.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The outcome of applying a provider event, the callback (ActionId 6): <see cref="StoreOutcomeResult.Result"/> is 1 applied, 2 already received, 3 ignored, 0 unknown payment,
    /// -29 a reference of another attempt, -50 an amount mismatch, or -11 a value out of range.
    /// </summary>
    public class StorePaymentEventResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the stored outcome of the event: 1 Applied, 2 Duplicate, 3 Ignored, 4 Refused.</summary>
        public byte? Outcome { get; set; }

        /// <summary>Gets or sets the attempt, or null.</summary>
        public int? AttemptId { get; set; }

        /// <summary>Gets or sets the order, or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the parish, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the order number, or null.</summary>
        public string? OrderNumber { get; set; }

        /// <summary>Gets or sets the sign-in user of the member, or null.</summary>
        public int? MemberUserId { get; set; }

        /// <summary>Gets or sets the attempt status after the event, or null.</summary>
        public byte? AttemptStatus { get; set; }

        /// <summary>Gets or sets the order status after the event, or null.</summary>
        public byte? OrderStatus { get; set; }

        /// <summary>Gets or sets the payment status of the order after the event, or null.</summary>
        public byte? PaymentStatus { get; set; }

        /// <summary>Gets or sets a value indicating whether this event marked the order paid.</summary>
        public bool MarkedPaid { get; set; }

        /// <summary>Gets or sets a value indicating whether this event revived an expired order.</summary>
        public bool Revived { get; set; }

        /// <summary>Gets or sets the refund the event created (a double or late payment), or null.</summary>
        public long? RefundId { get; set; }

        /// <summary>Gets or sets the amount of that refund, or null.</summary>
        public decimal? RefundAmount { get; set; }
    }

    /// <summary>
    /// The payment status of an order for its member (ActionId 7): no gateway data.
    /// </summary>
    public class StorePaymentStatusResult
    {
        /// <summary>Gets or sets the order.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the order number.</summary>
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the order status.</summary>
        public byte OrderStatus { get; set; }

        /// <summary>Gets or sets the name of the order status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment mode: 1 Pay At Handover, 2 Pay Online.</summary>
        public byte PaymentMode { get; set; }

        /// <summary>Gets or sets the payment status: 0 Not Applicable, 1 Awaiting, 2 Paid, 3 Partially Refunded, 4 Refunded.</summary>
        public byte PaymentStatus { get; set; }

        /// <summary>Gets or sets the name of the payment status.</summary>
        public string PaymentStatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount of the order.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the time the order was paid (UTC), or null.</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>Gets or sets the end of the hold of an unpaid order (UTC), or null.</summary>
        public DateTime? HoldEndsAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may start another payment.</summary>
        public bool CanRetry { get; set; }

        /// <summary>Gets or sets the number of attempts of the order.</summary>
        public int AttemptCount { get; set; }

        /// <summary>Gets or sets the status of the latest attempt, or null.</summary>
        public byte? LatestAttemptStatus { get; set; }

        /// <summary>Gets or sets the failure code of the latest attempt (1 Card Declined, 2 Provider Start Failed), or null.</summary>
        public byte? LatestFailureCode { get; set; }

        /// <summary>Gets or sets a value indicating whether a payment is being confirmed.</summary>
        public bool IsBeingConfirmed { get; set; }

        /// <summary>Gets or sets a value indicating whether a refund of the order is pending.</summary>
        public bool RefundPending { get; set; }
    }

    /// <summary>
    /// One row of the payments queue (ActionId 8).
    /// </summary>
    public class StorePaymentRowResult
    {
        /// <summary>Gets or sets the attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the payment number.</summary>
        public string PaymentNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the order.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the order number.</summary>
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the member.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the name of the member.</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the attempt status.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the failure code, or null.</summary>
        public byte? FailureCode { get; set; }

        /// <summary>Gets or sets a value indicating whether the payment is a double or late payment, not the order's payment.</summary>
        public bool IsExtra { get; set; }

        /// <summary>Gets or sets a value indicating whether an event named another amount than the stored one.</summary>
        public bool HasMismatch { get; set; }

        /// <summary>Gets or sets the time the attempt was created (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the time the attempt last changed (UTC).</summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>Gets or sets the time of the payment (UTC), or null.</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>Gets or sets the amount refunded so far.</summary>
        public decimal RefundedAmount { get; set; }

        /// <summary>Gets or sets the number of refunds not done yet.</summary>
        public int OpenRefundCount { get; set; }
    }

    /// <summary>
    /// The cards of the payments queue (ActionId 8, third result).
    /// </summary>
    public class StorePaymentCardsResult
    {
        /// <summary>Gets or sets the number of attempts awaiting payment (Created, Redirected, Processing).</summary>
        public int AwaitingCount { get; set; }

        /// <summary>Gets or sets the number of paid attempts.</summary>
        public int PaidCount { get; set; }

        /// <summary>Gets or sets the number of failed attempts.</summary>
        public int FailedCount { get; set; }

        /// <summary>Gets or sets the number of reversed attempts.</summary>
        public int ReversedCount { get; set; }

        /// <summary>Gets or sets the number of disputed attempts.</summary>
        public int DisputedCount { get; set; }

        /// <summary>Gets or sets the number of refunds Requested or Sent.</summary>
        public int RefundPendingCount { get; set; }

        /// <summary>Gets or sets the number of refunds Manual Pending.</summary>
        public int ManualPendingCount { get; set; }
    }

    /// <summary>
    /// One page of the payments queue with its cards.
    /// </summary>
    public class StorePaymentQueueResult
    {
        /// <summary>Gets or sets the page of payments.</summary>
        public PagedResult<StorePaymentRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the cards.</summary>
        public StorePaymentCardsResult Cards { get; set; } = new();
    }

    /// <summary>
    /// The header of one payment (ActionId 9, first result).
    /// </summary>
    public class StorePaymentHeaderResult: StorePaymentRowResult
    {
        /// <summary>Gets or sets the order status.</summary>
        public byte OrderStatus { get; set; }

        /// <summary>Gets or sets the payment status of the order.</summary>
        public byte OrderPaymentStatus { get; set; }

        /// <summary>Gets or sets the total of the order.</summary>
        public decimal OrderTotal { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null.</summary>
        public string? GatewayReference { get; set; }

        /// <summary>Gets or sets the account type (4 card), or null.</summary>
        public byte? AccountType { get; set; }

        /// <summary>Gets or sets the time the hosted page stops working (UTC), or null.</summary>
        public DateTime? PageExpiresAt { get; set; }

        /// <summary>Gets or sets what can still be refunded.</summary>
        public decimal RefundableAmount { get; set; }
    }

    /// <summary>
    /// One provider event of a payment (ActionId 9, second result): never the body.
    /// </summary>
    public class StorePaymentEventRowResult
    {
        /// <summary>Gets or sets the event identifier.</summary>
        public long EventId { get; set; }

        /// <summary>Gets or sets the gateway status, 0 to 7.</summary>
        public byte GatewayStatus { get; set; }

        /// <summary>Gets or sets the name of the gateway status.</summary>
        public string GatewayStatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the outcome: 1 Applied, 2 Duplicate, 3 Ignored, 4 Refused.</summary>
        public byte Outcome { get; set; }

        /// <summary>Gets or sets the name of the outcome.</summary>
        public string OutcomeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount the event named, or null.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the time the event was first received (UTC).</summary>
        public DateTime ReceivedAt { get; set; }

        /// <summary>Gets or sets how many times the event was received.</summary>
        public int ReceivedCount { get; set; }

        /// <summary>Gets or sets the time the event was last received (UTC).</summary>
        public DateTime LastReceivedAt { get; set; }
    }

    /// <summary>
    /// One refund of a payment (ActionId 9, third result).
    /// </summary>
    public class StorePaymentRefundRowResult
    {
        /// <summary>Gets or sets the refund identifier.</summary>
        public long RefundId { get; set; }

        /// <summary>Gets or sets the refund number (RF-000001).</summary>
        public string RefundNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the return that caused the refund, or null.</summary>
        public long? ReturnId { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind: 1 Cancelled Order, 2 Return, 3 Double Payment, 4 Late Payment.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the name of the kind.</summary>
        public string KindName { get; set; } = string.Empty;

        /// <summary>Gets or sets the status: 1 Requested, 2 Sent, 3 Done, 4 Failed, 5 Manual Pending.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the reference of the refund at the provider, or null.</summary>
        public string? GatewayRefundReference { get; set; }

        /// <summary>Gets or sets the failure code, or null.</summary>
        public byte? FailureCode { get; set; }

        /// <summary>Gets or sets the number of sends.</summary>
        public int AttemptCount { get; set; }

        /// <summary>Gets or sets the time of the next send (UTC), or null.</summary>
        public DateTime? NextRetryAt { get; set; }

        /// <summary>Gets or sets the user who approved the refund, or null for an automatic one.</summary>
        public int? ApprovedBy { get; set; }

        /// <summary>Gets or sets the name of that user, or null.</summary>
        public string? ApprovedByName { get; set; }

        /// <summary>Gets or sets the time the refund was created (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the time the refund last changed (UTC).</summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>Gets or sets the time the refund was done (UTC), or null.</summary>
        public DateTime? DoneAt { get; set; }
    }

    /// <summary>
    /// One status change of a payment or refund (ActionId 9, fourth result).
    /// </summary>
    public class StorePaymentHistoryResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public long HistoryId { get; set; }

        /// <summary>Gets or sets the refund the change is about, or null for the attempt.</summary>
        public long? RefundId { get; set; }

        /// <summary>Gets or sets the status before, or null.</summary>
        public byte? FromStatus { get; set; }

        /// <summary>Gets or sets the status after.</summary>
        public byte ToStatus { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets the user who made the change, or null for the provider or the system.</summary>
        public int? ChangedBy { get; set; }

        /// <summary>Gets or sets the time of the change (UTC).</summary>
        public DateTime ChangedAt { get; set; }
    }

    /// <summary>
    /// One payment for the parish office: the header, the events, the refunds and the history.
    /// </summary>
    public class StorePaymentDetailResult
    {
        /// <summary>Gets or sets the header.</summary>
        public StorePaymentHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the provider events, without their body.</summary>
        public List<StorePaymentEventRowResult> Events { get; set; } = [];

        /// <summary>Gets or sets the refunds.</summary>
        public List<StorePaymentRefundRowResult> Refunds { get; set; } = [];

        /// <summary>Gets or sets the history.</summary>
        public List<StorePaymentHistoryResult> History { get; set; } = [];
    }

    /// <summary>
    /// The totals of the payments report (ActionId 13, second result).
    /// </summary>
    public class StorePaymentReportTotalsResult
    {
        /// <summary>Gets or sets the number of payments.</summary>
        public int PaidCount { get; set; }

        /// <summary>Gets or sets the amount paid.</summary>
        public decimal PaidAmount { get; set; }

        /// <summary>Gets or sets the number of refunds done.</summary>
        public int RefundedCount { get; set; }

        /// <summary>Gets or sets the amount refunded.</summary>
        public decimal RefundedAmount { get; set; }

        /// <summary>Gets or sets the net amount: paid minus refunded.</summary>
        public decimal NetAmount { get; set; }

        /// <summary>Gets or sets the number of failed attempts.</summary>
        public int FailedCount { get; set; }
    }

    /// <summary>
    /// One day of the payments report (ActionId 13, first result).
    /// </summary>
    public class StorePaymentReportDayResult: StorePaymentReportTotalsResult
    {
        /// <summary>Gets or sets the day (UTC).</summary>
        public DateTime Day { get; set; }
    }

    /// <summary>
    /// The payments report: the days, newest first, and the totals.
    /// </summary>
    public class StorePaymentReportResult
    {
        /// <summary>Gets or sets the days.</summary>
        public List<StorePaymentReportDayResult> Days { get; set; } = [];

        /// <summary>Gets or sets the totals.</summary>
        public StorePaymentReportTotalsResult Totals { get; set; } = new();
    }

    /// <summary>
    /// The outcome of a refund request (ActionId 11): the refund and what the service needs to send it.
    /// </summary>
    public class StorePaymentRefundOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the refund, or null.</summary>
        public long? RefundId { get; set; }

        /// <summary>Gets or sets the refund number, or null.</summary>
        public string? RefundNumber { get; set; }

        /// <summary>Gets or sets the attempt, or null.</summary>
        public int? AttemptId { get; set; }

        /// <summary>Gets or sets the order, or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the parish, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the amount, or null.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null.</summary>
        public string? GatewayReference { get; set; }

        /// <summary>Gets or sets the refund status, or null.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the key had already been used (the first refund is answered).</summary>
        public bool Replayed { get; set; }
    }

    /// <summary>
    /// The outcome of recording the result of a refund (ActionIds 12 and 14).
    /// </summary>
    public class StorePaymentRefundRecordResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the refund, or null.</summary>
        public long? RefundId { get; set; }

        /// <summary>Gets or sets the refund status after the call, or null.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the attempt, or null.</summary>
        public int? AttemptId { get; set; }

        /// <summary>Gets or sets the order, or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the payment status of the order after the call, or null.</summary>
        public byte? PaymentStatus { get; set; }

        /// <summary>Gets or sets the attempt status after the call, or null.</summary>
        public byte? AttemptStatus { get; set; }
    }

    /// <summary>
    /// A refund due to be sent to the provider (ActionId 10, third result): what the gateway call needs.
    /// </summary>
    public class StorePaymentRefundDueResult
    {
        /// <summary>Gets or sets the refund.</summary>
        public long RefundId { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the attempt, the PaymentId at the provider.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the order.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the amount to give back.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null.</summary>
        public string? GatewayReference { get; set; }

        /// <summary>Gets or sets how many times the refund was sent.</summary>
        public int AttemptCount { get; set; }

        /// <summary>Gets or sets the key the refund is sent with.</summary>
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// A refund waiting to be sent after a cancel or a return (ActionId 15).
    /// </summary>
    public class StorePaymentRefundPendingResult: StorePaymentRefundDueResult
    {
        /// <summary>Gets or sets the return that caused the refund, or null.</summary>
        public long? ReturnId { get; set; }

        /// <summary>Gets or sets the refund status: 1 Requested, 2 Sent.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// An attempt the job just expired (ActionId 10, second result).
    /// </summary>
    public class StorePaymentExpiredAttemptResult
    {
        /// <summary>Gets or sets the attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the order.</summary>
        public long OrderId { get; set; }
    }

    /// <summary>
    /// The answer of one step of the payment job (ActionId 10): the attempts expired and the refunds due.
    /// </summary>
    public class StorePaymentJobResult
    {
        /// <summary>Gets or sets the number of attempts expired.</summary>
        public int Expired { get; set; }

        /// <summary>Gets or sets the attempts expired.</summary>
        public List<StorePaymentExpiredAttemptResult> Attempts { get; set; } = [];

        /// <summary>Gets or sets the refunds due to be sent now.</summary>
        public List<StorePaymentRefundDueResult> Refunds { get; set; } = [];
    }

    /// <summary>
    /// The answer of a started online payment: the address of the hosted page the browser is sent to, once. Nothing else about the gateway is answered.
    /// </summary>
    public class StorePaymentCheckoutResult
    {
        /// <summary>Gets or sets the address of the provider's hosted payment page (it holds a one-time token and is never stored or logged).</summary>
        public string RedirectUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the payment number (PA-000001).</summary>
        public string PaymentNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the order.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the time the hosted page stops working (UTC).</summary>
        public DateTime PageExpiresAt { get; set; }
    }
}