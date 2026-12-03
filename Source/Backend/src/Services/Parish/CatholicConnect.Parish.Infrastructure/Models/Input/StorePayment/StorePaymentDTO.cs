namespace CatholicConnect.Parish.Infrastructure.Models.Input.StorePayment
{
    /// <summary>
    /// Input DTO of the payment settings of the parish (Online Payment tab, Settings): whether online payment is on, whether pay at pickup stays allowed and the hold of an unpaid
    /// online order. Bound from the JSON body of StorePaymentOfficeController.SavePaymentSettings.
    /// </summary>
    public class StorePaymentSettingDTO
    {
        /// <summary>Gets or sets a value indicating whether members may pay online (turning it on needs a ready merchant account).</summary>
        public bool OnlinePaymentEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether a pickup order may still be paid at pickup.</summary>
        public bool AllowPayAtPickup { get; set; }

        /// <summary>Gets or sets the minutes an unpaid online order is held, 5 to 240.</summary>
        public int PaymentHoldMinutes { get; set; }
    }

    /// <summary>
    /// Input DTO of the payment settings of the parish at MattMoney (a copy of Donor's Payment Settings): MattMoney's organisation id, the Organization Key and the Application Key (both write-only:
    /// they are never returned; null keeps the stored one) and the accepted methods. Bound from the JSON body of StorePaymentOfficeController.SavePaymentAccount.
    /// </summary>
    public class StorePaymentAccountDTO
    {
        /// <summary>Gets or sets the organisation id at MattMoney.</summary>
        public int ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the Organization Key, or null to keep the key already saved; it is encrypted in SQL Server and never shown again.</summary>
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the Application Key of the parish's store product, or null to keep the key already saved; it is encrypted in SQL Server and never shown again.</summary>
        public string? AppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the account takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the account takes bank accounts (eCheck).</summary>
        public bool IsAchEnabled { get; set; }
    }

    /// <summary>
    /// Input DTO that carries the settings-only values of the service to the procedure when the merchant account is saved: the passphrase the key is encrypted with. It is never bound
    /// from a request.
    /// </summary>
    public class StorePaymentAccountSaveDTO: StorePaymentAccountDTO
    {
        /// <summary>Gets or sets the passphrase the key is encrypted with (a secret of the settings).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the start of an online payment: the order and the submission key. The amount is never part of it: the server uses the stored total of the order. Bound from the
    /// JSON body of StoreShopController.StartPayment.
    /// </summary>
    public class StorePaymentStartDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the key of this start (a repeat with the same key answers the same attempt).</summary>
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO that carries the passphrase to the procedure when an attempt is started. It is never bound from a request.
    /// </summary>
    public class StorePaymentAttemptStartDTO: StorePaymentStartDTO
    {
        /// <summary>Gets or sets the passphrase the merchant key is decrypted with, or null when none is set.</summary>
        public string? EncryptionKey { get; set; }
    }

    /// <summary>
    /// Input DTO that records the answer of the provider to a checkout start: the time the page stops working, or the failure code when the provider refused or was not reachable.
    /// </summary>
    public class StorePaymentStartRecordDTO
    {
        /// <summary>Gets or sets the attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the time the hosted page stops working (UTC), or null on a failure.</summary>
        public DateTime? PageExpiresAt { get; set; }

        /// <summary>Gets or sets the failure code (2 the provider could not start the checkout), or null on success.</summary>
        public byte? FailureCode { get; set; }
    }

    /// <summary>
    /// Input DTO of the status of the payment of an order for the return page: the order and, optionally, the attempt the return was about.
    /// </summary>
    public class StorePaymentStatusDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the attempt the return was about (it must belong to the order), or null for the order's latest.</summary>
        public int? AttemptId { get; set; }
    }

    /// <summary>
    /// Input DTO of the hosted-page return that the provider redirected the browser to: the signed values. The return is a hint, never proof of payment. Bound from the JSON body of
    /// StoreShopController.ConfirmReturn.
    /// </summary>
    public class StorePaymentReturnDTO
    {
        /// <summary>Gets or sets the order the member is paying.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the payment identifier at the provider: the attempt id.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the partner user (it must be the signed-in member).</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the payer's identifier at the provider.</summary>
        public int MMUserId { get; set; }

        /// <summary>Gets or sets the result code of the return.</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider, or null.</summary>
        public string? RefId { get; set; }

        /// <summary>Gets or sets the total amount as text, or null.</summary>
        public string? TotalAmount { get; set; }

        /// <summary>Gets or sets the time of the return in Unix seconds.</summary>
        public long T { get; set; }

        /// <summary>Gets or sets the hex HMAC-SHA256 signature of the return.</summary>
        public string Sig { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the payments queue: paging, search and sort of the base plus the attempt status and the days. Bound from the query string of
    /// StorePaymentOfficeController.GetPayments.
    /// </summary>
    public class StorePaymentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the attempt status to list (1 to 9), or null for all.</summary>
        public byte? AttemptStatus { get; set; }

        /// <summary>Gets or sets the first day (UTC) of the creation of the attempts, or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (UTC) of the creation of the attempts, or null.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Input DTO that names one payment attempt.
    /// </summary>
    public class StorePaymentIdDTO
    {
        /// <summary>Gets or sets the payment attempt.</summary>
        public int AttemptId { get; set; }
    }

    /// <summary>
    /// Input DTO of the payments report: the days.
    /// </summary>
    public class StorePaymentReportQueryDTO
    {
        /// <summary>Gets or sets the first day (UTC), or null for 30 days before the last day.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (UTC), or null for today.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Input DTO of a refund request of the office: a cancelled paid order or a return, the amount (or what is left), the reason and the key. Bound from the JSON body of
    /// StorePaymentOfficeController.RequestRefund.
    /// </summary>
    public class StorePaymentRefundRequestDTO
    {
        /// <summary>Gets or sets the cancelled paid order to refund in full, or null when the refund is for a return.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the return to refund, or null when the refund is for a cancelled order.</summary>
        public long? ReturnId { get; set; }

        /// <summary>Gets or sets the amount to refund, or null for what is left of the payment.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the reason of the refund.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the key of this request (a repeat answers the first refund).</summary>
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO that carries a refund request to the procedure with the one value the service decides: whether the gateway has no refund call. It is never bound from a request.
    /// </summary>
    public class StorePaymentRefundCreateDTO: StorePaymentRefundRequestDTO
    {
        /// <summary>Gets or sets a value indicating whether the refund is created Manual Pending because the gateway has no refund call.</summary>
        public bool ManualOnly { get; set; }
    }

    /// <summary>
    /// Input DTO that names one refund and the payment it belongs to (a retry).
    /// </summary>
    public class StorePaymentRefundIdDTO
    {
        /// <summary>Gets or sets the refund.</summary>
        public long RefundId { get; set; }

        /// <summary>Gets or sets the payment attempt the refund belongs to.</summary>
        public int AttemptId { get; set; }
    }

    /// <summary>
    /// Input DTO that closes a refund the office made by hand in the provider's admin: the reference typed from there.
    /// </summary>
    public class StorePaymentRefundDoneDTO
    {
        /// <summary>Gets or sets the refund.</summary>
        public long RefundId { get; set; }

        /// <summary>Gets or sets the reference of the refund at the provider.</summary>
        public string GatewayRefundReference { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the body of a provider callback (the contract of the Donor MattMoney phase): the reference, the payment id, the member, the status and an optional amount and
    /// event key. Bound from the JSON body of StorePaymentCallbackController.Callback after the signature was checked.
    /// </summary>
    public class StorePaymentCallbackDTO
    {
        /// <summary>Gets or sets the reference of the payment at the provider.</summary>
        public string ProviderReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment identifier: the attempt id.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the partner user (the member); not trusted for access.</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the status: 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed, 7 Pending.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the provider's failure text: never stored, never logged, never shown.</summary>
        public string? FailedReason { get; set; }

        /// <summary>Gets or sets the amount the provider names, when it sends one; it is checked against the stored amount and never trusted.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the unique event key of the provider, when it sends one.</summary>
        public string? EventKey { get; set; }
    }

    /// <summary>
    /// Input DTO that carries a verified callback to the procedure: the values of the body plus the SHA-256 of the raw body and the failure code of a rejection.
    /// </summary>
    public class StorePaymentEventDTO
    {
        /// <summary>Gets or sets the attempt (the gateway PaymentId).</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the reference of the payment at the provider.</summary>
        public string GatewayReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the status of the event, 0 to 7.</summary>
        public int GatewayStatus { get; set; }

        /// <summary>Gets or sets the SHA-256 of the raw body.</summary>
        public byte[] BodyHash { get; set; } = [];

        /// <summary>Gets or sets the provider's event key, or null.</summary>
        public string? EventKey { get; set; }

        /// <summary>Gets or sets the amount the provider names, or null.</summary>
        public decimal? Amount { get; set; }

        /// <summary>Gets or sets the fixed failure code of a rejection, or null.</summary>
        public byte? FailureCode { get; set; }
    }

    /// <summary>
    /// Input DTO that finds the refunds waiting to be sent after a cancel or a return.
    /// </summary>
    public class StorePaymentRefundLookupDTO
    {
        /// <summary>Gets or sets the cancelled order, or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the return, or null.</summary>
        public long? ReturnId { get; set; }

        /// <summary>Gets or sets the parish to look in when there is no signed-in parish (a callback), or null for the signed-in parish.</summary>
        public int? ParishId { get; set; }
    }

    /// <summary>
    /// Input DTO that records the result of a refund call.
    /// </summary>
    public class StorePaymentRefundResultDTO
    {
        /// <summary>Gets or sets the parish of the refund; the job and a callback have no signed-in parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the refund.</summary>
        public long RefundId { get; set; }

        /// <summary>Gets or sets the status to record: 2 Sent, 3 Done, 4 Failed, 5 Manual Pending.</summary>
        public byte RefundStatus { get; set; }

        /// <summary>Gets or sets the reference of the refund at the provider, or null.</summary>
        public string? GatewayRefundReference { get; set; }

        /// <summary>Gets or sets the failure code, or null.</summary>
        public byte? FailureCode { get; set; }
    }

    /// <summary>
    /// The card or bank account a member types on the checkout page (it passes through the API in memory only: nothing stores or logs it).
    /// </summary>
    public class StorePayMethodDTO
    {
        /// <summary>Gets or sets the method: 1 Card, 2 eCheck.</summary>
        public int MethodType { get; set; }

        /// <summary>Gets or sets the holder's first name.</summary>
        public string HolderFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's last name.</summary>
        public string HolderLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the card type (1 American Express, 2 Discover, 3 MasterCard, 4 Visa), or null.</summary>
        public int? CardType { get; set; }

        /// <summary>Gets or sets the card number, or null.</summary>
        public string? CardNumber { get; set; }

        /// <summary>Gets or sets the expiry month, or null.</summary>
        public int? ExpirationMonth { get; set; }

        /// <summary>Gets or sets the expiry year, or null.</summary>
        public int? ExpirationYear { get; set; }

        /// <summary>Gets or sets the card security code, or null.</summary>
        public string? Cvv { get; set; }

        /// <summary>Gets or sets the bank account holder type (0 Personal, 1 Business), or null.</summary>
        public int? AchHolderType { get; set; }

        /// <summary>Gets or sets the bank routing number, or null.</summary>
        public string? RoutingNumber { get; set; }

        /// <summary>Gets or sets the bank account number, or null.</summary>
        public string? AccountNumber { get; set; }
    }

    /// <summary>
    /// The request of Pay Order: the order, the submission key and the card or bank account.
    /// </summary>
    public class StorePayOrderDTO: StorePayMethodDTO
    {
        /// <summary>Gets or sets the order of the signed-in member.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the submission key (the same key answers the same attempt).</summary>
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The call that stores the card or bank account with the provider: the typed method plus the keys and the payer's e-mail.
    /// </summary>
    public class StorePaymentAccountRequestDTO: StorePayMethodDTO
    {
        /// <summary>Gets or sets the Organization Key (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the Application Key (decrypted for the call only).</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's e-mail, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// The charge of the stored account.
    /// </summary>
    public class StorePaymentChargeDTO
    {
        /// <summary>Gets or sets the attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the amount (the stored order total).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the method: 1 Card, 2 eCheck.</summary>
        public int MethodType { get; set; }

        /// <summary>Gets or sets the card type, or null.</summary>
        public int? CardType { get; set; }

        /// <summary>Gets or sets the Organization Key (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the Application Key (decrypted for the call only).</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the token of the stored account.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the second token, or null.</summary>
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the payer's e-mail, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// The payment method and MattMoney's fuzeID written on a payment attempt (the model of Donor's saved method: the token, the last 4 digits and the display fields; never the full number, the CVV, the routing or the account number).
    /// </summary>
    public class StorePaymentMethodRecordDTO
    {
        /// <summary>Gets or sets the attempt.</summary>
        public int AttemptId { get; set; }

        /// <summary>Gets or sets the method: 1 Card, 2 eCheck, or null to leave it.</summary>
        public byte? MethodType { get; set; }

        /// <summary>Gets or sets the card type, or null.</summary>
        public byte? CardType { get; set; }

        /// <summary>Gets or sets the last 4 digits of the card or account, or null.</summary>
        public string? Last4 { get; set; }

        /// <summary>Gets or sets the card expiry month, or null.</summary>
        public byte? ExpirationMonth { get; set; }

        /// <summary>Gets or sets the card expiry year, or null.</summary>
        public short? ExpirationYear { get; set; }

        /// <summary>Gets or sets the bank account holder type, or null.</summary>
        public byte? AchHolderType { get; set; }

        /// <summary>Gets or sets the holder's first name, or null.</summary>
        public string? HolderFirstName { get; set; }

        /// <summary>Gets or sets the holder's last name, or null.</summary>
        public string? HolderLastName { get; set; }

        /// <summary>Gets or sets MattMoney's token of the stored account, or null.</summary>
        public string? Token { get; set; }

        /// <summary>Gets or sets MattMoney's second token, or null.</summary>
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets MattMoney's fuzeID of the sale, or null.</summary>
        public long? FuzeId { get; set; }
    }

    /// <summary>
    /// The passphrase the keys of a parish are decrypted with for a provider call.
    /// </summary>
    public class StorePaymentKeyQueryDTO
    {
        /// <summary>Gets or sets the passphrase (a secret of the settings, never a request value).</summary>
        public string EncryptionKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish when there is no signed-in user (the webhook), or null for the parish of the signed-in user.</summary>
        public int? ParishId { get; set; }
    }

    /// <summary>
    /// The MattMoney transaction reference a webhook names.
    /// </summary>
    public class StorePaymentReferenceDTO
    {
        /// <summary>Gets or sets the reference (TransRefID).</summary>
        public string GatewayReference { get; set; } = string.Empty;
    }
}
