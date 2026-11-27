namespace CatholicConnect.Payments.Models
{
    /// <summary>
    /// What the gateway needs to open the hosted page of one payment: the merchant, the payment, the amount and the payer. The amount is the stored total of the order, never a
    /// value of the browser.
    /// </summary>
    public class PaymentCheckoutRequest
    {
        /// <summary>Gets or sets the merchant key of the parish (secret, decrypted for this call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment identifier at the provider: the payment attempt id.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the partner user: the signed-in member's user id.</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the amount to charge.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the currency code of the amount, or null for the account's currency.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the address the provider sends the browser back to (a server setting, allow-listed at the provider).</summary>
        public string ReturnUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address of the payer (sent, never stored or logged).</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the first name of the payer (sent, never stored or logged).</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name of the payer (sent, never stored or logged).</summary>
        public string? LastName { get; set; }
    }

    /// <summary>
    /// The answer of a checkout start.
    /// </summary>
    public class PaymentCheckoutResult
    {
        /// <summary>Gets or sets how the start ended.</summary>
        public PaymentCheckoutOutcome Outcome { get; set; }

        /// <summary>Gets or sets the address of the hosted page (it holds a one-time token: it is returned to the browser once and never stored or logged), or null.</summary>
        public string? ProfileUrl { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider when the start already knows it, or null (MattMoney tells it in the first callback).</summary>
        public string? GatewayReference { get; set; }

        /// <summary>Gets or sets the time the hosted page stops working (UTC), or null.</summary>
        public DateTime? PageExpiresAt { get; set; }
    }

    /// <summary>
    /// What the gateway needs to ask the status of a payment.
    /// </summary>
    public class PaymentStatusRequest
    {
        /// <summary>Gets or sets the merchant key of the parish (secret, decrypted for this call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment identifier at the provider: the payment attempt id.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null when it is not known yet.</summary>
        public string? GatewayReference { get; set; }
    }

    /// <summary>
    /// The answer of a status inquiry.
    /// </summary>
    public class PaymentStatusResult
    {
        /// <summary>Gets or sets how the inquiry ended.</summary>
        public PaymentStatusOutcome Outcome { get; set; }

        /// <summary>Gets or sets the status the provider answered, or null when it is not known.</summary>
        public PaymentGatewayStatus? Status { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null.</summary>
        public string? GatewayReference { get; set; }
    }

    /// <summary>
    /// What the gateway needs to refund a payment, in full or in part.
    /// </summary>
    public class PaymentRefundRequest
    {
        /// <summary>Gets or sets the refund identifier of the store.</summary>
        public long RefundId { get; set; }

        /// <summary>Gets or sets the payment identifier at the provider: the payment attempt id.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider.</summary>
        public string GatewayReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount to give back.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the currency code of the amount, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the idempotency key of the refund (a repeat must not refund twice).</summary>
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of a refund call.
    /// </summary>
    public class PaymentRefundResult
    {
        /// <summary>Gets or sets how the refund call ended.</summary>
        public PaymentRefundOutcome Outcome { get; set; }

        /// <summary>Gets or sets the reference of the refund at the provider, or null.</summary>
        public string? GatewayRefundReference { get; set; }
    }

    /// <summary>
    /// The hosted-page return as the browser was redirected with it: the signed values the signature covers.
    /// </summary>
    public class PaymentReturnData
    {
        /// <summary>Gets or sets the time of the return, in Unix seconds.</summary>
        public long T { get; set; }

        /// <summary>Gets or sets the payment identifier at the provider.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the partner user (the member).</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the payer's identifier at the provider.</summary>
        public int MMUserId { get; set; }

        /// <summary>Gets or sets the result code of the return.</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null.</summary>
        public string? RefId { get; set; }

        /// <summary>Gets or sets the total amount as text, or null.</summary>
        public string? TotalAmount { get; set; }

        /// <summary>Gets or sets the hex HMAC-SHA256 signature.</summary>
        public string Signature { get; set; } = string.Empty;
    }

    /// <summary>
    /// The JSON body of the MattMoney call that opens the hosted page (the PascalCase names of the contract).
    /// </summary>
    public class MattMoneyAccessTokenBody
    {
        /// <summary>Gets or sets the merchant key.</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the product key.</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment identifier.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the partner user.</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the payer's provider identifier (0: the hosted page creates the account).</summary>
        public int MMUserId { get; set; }

        /// <summary>Gets or sets the amount bound to the token.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets a value indicating whether the payment repeats (always false: no saved methods).</summary>
        public bool IsRecurring { get; set; }

        /// <summary>Gets or sets a value indicating whether the payer changes the saved account (always false).</summary>
        public bool IsChangeAccount { get; set; }

        /// <summary>Gets or sets the return address.</summary>
        public string RedirectUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's last name.</summary>
        public string LastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The JSON answer of the MattMoney call that opens the hosted page.
    /// </summary>
    public class MattMoneyAccessTokenAnswer
    {
        /// <summary>Gets or sets the result code: 0 accepted.</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets the provider's text (never logged or shown).</summary>
        public string? ResultDetail { get; set; }

        /// <summary>Gets or sets the access token (not used: it is part of the page address).</summary>
        public string? AccessToken { get; set; }

        /// <summary>Gets or sets the address of the hosted page.</summary>
        public string? ProfileUrl { get; set; }

        /// <summary>Gets or sets the time the token stops working, or null.</summary>
        public DateTime? ExpiresOn { get; set; }
    }
}
