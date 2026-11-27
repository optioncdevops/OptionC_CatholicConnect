namespace CatholicConnect.Payments.Constants
{
    /// <summary>
    /// Texts of the exceptions the payment project throws at start-up (never shown to a user).
    /// </summary>
    public static class PaymentMessages
    {
        /// <summary>The MattMoney provider is selected and a setting is missing or invalid.</summary>
        public const string MattMoneySettingsInvalid = "The MattMoney payment settings are missing or invalid: BaseUrl and ReturnUrl must be absolute https addresses (http only for a loopback host), AppKey is required, OrgKeyEncryptionKey needs at least 32 characters, the callback secret needs at least 32 characters and TimeoutSeconds must be above zero.";

        /// <summary>The payment provider setting names no implementation.</summary>
        public const string ProviderNotSupported = "The payment provider is not supported: use Fake or MattMoney.";

        /// <summary>The refund call was made on a gateway that has no refund API.</summary>
        public const string RefundNotSupported = "This payment gateway has no refund call.";
    }

    /// <summary>
    /// Log templates of the payment project: ids and codes only, never a key, token, address, name, body or processor text.
    /// </summary>
    public static class PaymentLogMessages
    {
        /// <summary>Log text: a provider call failed at the transport or with an HTTP status. {Call} is the call name, {Status} the HTTP status or 0.</summary>
        public const string ProviderCallFailed = "The payment provider call {Call} failed with status {Status}";

        /// <summary>Log text: the provider refused a call. {Call} is the call name, {ResultCode} the provider result code (the provider's text is never logged).</summary>
        public const string ProviderRefused = "The payment provider refused the call {Call} with result code {ResultCode}";
    }
}
