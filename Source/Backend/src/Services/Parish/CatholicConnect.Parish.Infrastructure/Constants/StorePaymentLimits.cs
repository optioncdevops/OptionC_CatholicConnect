namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits and the coded values of the online payment of the Virtual Store (Phase D, scripts 594 to 598): the ranges of the payment settings, the lengths of the references,
    /// the attempt, refund and gateway statuses and the sort keys of the payments queue. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class StorePaymentLimits
    {
        /// <summary>The shortest hold of an unpaid online order, in minutes (check of the setting).</summary>
        public const int HoldMinutesMin = 5;

        /// <summary>The longest hold of an unpaid online order, in minutes (check of the setting).</summary>
        public const int HoldMinutesMax = 240;

        /// <summary>The longest merchant key (the SQL parameter is nvarchar(200)).</summary>
        public const int OrgKeyMaxLength = 200;

        /// <summary>The largest provider organisation identifier.</summary>
        public const int ProviderOrganizationIdMax = int.MaxValue;

        /// <summary>The longest reference of a payment or a refund at the provider (nvarchar(100)).</summary>
        public const int GatewayReferenceMaxLength = 100;

        /// <summary>The longest refund reason (nvarchar(250)).</summary>
        public const int RefundReasonMaxLength = 250;

        /// <summary>The longest provider event key (nvarchar(100)).</summary>
        public const int EventKeyMaxLength = 100;

        /// <summary>The longest failure text of a callback that the validator accepts (never stored or logged).</summary>
        public const int FailedReasonMaxLength = 500;

        /// <summary>The longest total amount text of a return (as sent by the provider).</summary>
        public const int ReturnAmountMaxLength = 20;

        /// <summary>The name of the configuration section of the payment gateway settings (the provider, the callback secret and the fake controls).</summary>
        public const string PaymentSettingsSection = "StorePayment";

        /// <summary>The payment mode Pay At Handover (cash or check at pickup or on delivery).</summary>
        public const byte PaymentModeAtHandover = 1;

        /// <summary>The payment mode Pay Online.</summary>
        public const byte PaymentModeOnline = 2;

        /// <summary>The first attempt status (Created).</summary>
        public const byte AttemptStatusMin = 1;

        /// <summary>The last attempt status (Disputed).</summary>
        public const byte AttemptStatusMax = 9;

        /// <summary>The first gateway status of a callback (New).</summary>
        public const int GatewayStatusMin = 0;

        /// <summary>The last gateway status of a callback (Pending).</summary>
        public const int GatewayStatusMax = 7;

        /// <summary>The length of the SHA-256 hash of a callback body in bytes (binary(32)).</summary>
        public const int BodyHashLength = 32;

        /// <summary>The highest result code a hosted-page return may carry.</summary>
        public const int ReturnResultCodeMax = 99;

        /// <summary>The attempt failure code: the card was declined (a Rejected callback).</summary>
        public const byte FailureCardDeclined = 1;

        /// <summary>The attempt failure code: the provider refused or could not be reached when the checkout started.</summary>
        public const byte FailureProviderStartFailed = 2;

        /// <summary>The refund status Sent (no answer yet: the job sends it again with a back-off).</summary>
        public const byte RefundStatusSent = 2;

        /// <summary>The refund status Done.</summary>
        public const byte RefundStatusDone = 3;

        /// <summary>The refund status Failed (declined by the provider).</summary>
        public const byte RefundStatusFailed = 4;

        /// <summary>The refund status Manual Pending (the office refunds in the provider's admin and closes it).</summary>
        public const byte RefundStatusManualPending = 5;

        /// <summary>The refund failure code: the provider declined the refund.</summary>
        public const byte RefundFailureDeclined = 2;

        /// <summary>The refund failure code: the refund is made by hand.</summary>
        public const byte RefundFailureManual = 4;

        /// <summary>The gateway status Funded (the money arrived).</summary>
        public const int GatewayStatusFunded = 3;

        /// <summary>The gateway status Reversal (the money was returned).</summary>
        public const int GatewayStatusReversal = 5;

        /// <summary>The attempt status Redirected (the member is on the hosted page).</summary>
        public const byte AttemptStatusRedirected = 2;

        /// <summary>The attempt status Processing.</summary>
        public const byte AttemptStatusProcessing = 3;

        /// <summary>The attempt status Paid.</summary>
        public const byte AttemptStatusPaid = 4;

        /// <summary>The sort key of the payments queue by date.</summary>
        public const string SortByDate = "date";

        /// <summary>The sort key of the payments queue by amount.</summary>
        public const string SortByAmount = "amount";

        /// <summary>The sort key of the payments queue by status.</summary>
        public const string SortByStatus = "status";
    }
}
