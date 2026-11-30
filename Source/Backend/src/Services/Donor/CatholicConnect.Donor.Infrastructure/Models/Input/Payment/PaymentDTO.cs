namespace CatholicConnect.Donor.Infrastructure.Models.Input.Payment
{
    /// <summary>
    /// The status a payment moves to and the reason of a rejection: the part of a gateway result and of a webhook update that
    /// Donor.usp_Payment_Manage applies (contract v3 section 5).
    /// </summary>
    public class PaymentStatusDTO
    {
        /// <summary>Gets or sets MattMoney's transaction reference (transRefID as text).</summary>
        public string ProviderReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the new status: 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal or 6 Disputed.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets MattMoney's reason of a rejection (at most 250 characters).</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// A gateway result applied to one donation the API has just saved (Donor.usp_Payment_Manage ActionId 1). Built by the service from
    /// IPaymentGateway's answer, never bound from a request.
    /// </summary>
    public class PaymentApplyDTO: PaymentStatusDTO
    {
        /// <summary>Gets or sets the donation.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets MattMoney's fuzeID of the sale (needed to void or refund), or null.</summary>
        public long? ProviderFuzeId { get; set; }

        /// <summary>Gets or sets the saved method the donation was charged to, or null.</summary>
        public int? PaymentMethodId { get; set; }
    }

    /// <summary>
    /// The organisation a key is read for (Donor.usp_PaymentProvider_Manage ActionId 1), with the passphrase from the settings.
    /// </summary>
    public class PaymentOrganizationKeyQueryDTO
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the passphrase of the OrgKeys (MattMoney:OrgKeyEncryptionKey).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST PaymentSettings/Save (Admin): MattMoney's id of the Admin's organisation, its OrgKey and the methods it takes. The
    /// organisation is the token's, never a value of the request.
    /// </summary>
    public class PaymentSettingsDTO
    {
        /// <summary>Gets or sets MattMoney's id of the organisation (MattMoney's OrganizationID).</summary>
        public int ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the OrgKey MattMoney issued, or null to keep the stored one (write-only: it is never read back).</summary>
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the AppKey of the organisation's "Catholic Connect Donor" product at MattMoney (an AppKey belongs to one organisation), or null to keep the stored one (write-only).</summary>
        public string? AppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes bank accounts (eCheck).</summary>
        public bool IsAchEnabled { get; set; }
    }

    /// <summary>
    /// The settings saved for an organisation (Donor.usp_PaymentProvider_Manage ActionId 3): the body plus the organisation and the passphrase.
    /// Built by the service, never bound from a request.
    /// </summary>
    public class PaymentSettingsSaveDTO: PaymentSettingsDTO
    {
        /// <summary>Gets or sets the organisation (UserContextData.OrganizationId).</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the passphrase of the OrgKeys (MattMoney:OrgKeyEncryptionKey).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The organisation a donor's saved methods belong to (GET PaymentMethod/List). The donor is the token's user.
    /// </summary>
    public class PaymentMethodQueryDTO
    {
        /// <summary>Gets or sets the organisation the methods are saved for.</summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// The fields of a saved method that are shown and stored as they are typed (holder, type, card type and expiry, bank holder type).
    /// </summary>
    public class PaymentMethodBaseDTO: PaymentMethodQueryDTO
    {
        /// <summary>Gets or sets the method type: 1 Card, 2 eCheck (bank account).</summary>
        public int MethodType { get; set; }

        /// <summary>Gets or sets the holder's first name (at most 32 characters: letters, space, apostrophe, hyphen).</summary>
        public string HolderFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's last name (at most 32 characters).</summary>
        public string HolderLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the card type of a card: 1 American Express, 2 Discover, 3 MasterCard, 4 Visa.</summary>
        public int? CardType { get; set; }

        /// <summary>Gets or sets the expiry month of a card (1 to 12).</summary>
        public int? ExpirationMonth { get; set; }

        /// <summary>Gets or sets the expiry year of a card (four digits).</summary>
        public int? ExpirationYear { get; set; }

        /// <summary>Gets or sets the holder type of a bank account: 0 Personal, 1 Business.</summary>
        public int? AchHolderType { get; set; }
    }

    /// <summary>
    /// The body of POST PaymentMethod/Add and the new method of Make Donation: a card or a bank account as the donor typed it. The card number,
    /// the CVV, the routing and the account numbers are sent to MattMoney once and never stored or logged (contract v3 section 1).
    /// </summary>
    public class PaymentMethodAddDTO: PaymentMethodBaseDTO
    {
        /// <summary>Gets or sets the card number (digits only; American Express 15, the others 16).</summary>
        public string? CardNumber { get; set; }

        /// <summary>Gets or sets the card security code (3 or 4 digits).</summary>
        public string? Cvv { get; set; }

        /// <summary>Gets or sets the bank routing number (9 digits).</summary>
        public string? RoutingNumber { get; set; }

        /// <summary>Gets or sets the bank account number (7 to 17 digits).</summary>
        public string? AccountNumber { get; set; }
    }

    /// <summary>
    /// A card or bank account sent to the gateway to be stored (IPaymentGateway.CreateAccountAsync): the typed fields plus the payer's e-mail.
    /// Built by the service, never bound from a request.
    /// </summary>
    public class PaymentAccountRequestDTO: PaymentMethodAddDTO
    {
        /// <summary>Gets or sets the payer's e-mail (from UserContextData), or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// A method stored for the signed-in donor (Donor.usp_PaymentMethod_Manage ActionId 1): the typed fields without the full numbers, plus
    /// MattMoney's tokens and the last 4 digits. Built by the service, never bound from a request.
    /// </summary>
    public class PaymentMethodSaveDTO: PaymentMethodBaseDTO
    {
        /// <summary>Gets or sets MattMoney's account token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets MattMoney's secondary token, or null.</summary>
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the last 4 digits of the card or account number.</summary>
        public string Last4 { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST PaymentMethod/SetPrimary and PaymentMethod/Delete: one of the signed-in donor's methods.
    /// </summary>
    public class PaymentMethodKeyDTO
    {
        /// <summary>Gets or sets the saved method.</summary>
        public int PaymentMethodId { get; set; }
    }

    /// <summary>
    /// One of the signed-in donor's methods of an organisation, read with its token for a charge (Donor.usp_PaymentMethod_Manage ActionId 4).
    /// </summary>
    public class PaymentMethodLookupDTO: PaymentMethodKeyDTO
    {
        /// <summary>Gets or sets the organisation the method must belong to.</summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// The Primary method of a donor of an organisation (Donor.usp_PaymentMethod_Manage ActionId 6): the signed-in donor (Wishlist Pay) or the
    /// donor of a claimed instalment (the daily job).
    /// </summary>
    public class PaymentMethodPrimaryQueryDTO
    {
        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// The payment of Make Donation (one-time donations and schedules): one of the donor's saved methods, or a new card / bank account that is
    /// saved first (the first one becomes Primary). Exactly one of the two is given.
    /// </summary>
    public class PaymentChoiceDTO
    {
        /// <summary>Gets or sets one of the donor's saved methods of the organisation given to, or null.</summary>
        public int? PaymentMethodId { get; set; }

        /// <summary>Gets or sets a new card or bank account, or null (its OrganizationId is the organisation given to, set by the server).</summary>
        public PaymentMethodAddDTO? NewPaymentMethod { get; set; }
    }

    /// <summary>
    /// A charge sent to the gateway (IPaymentGateway.ChargeAsync): our donation, its amount, the organisation and the stored method.
    /// </summary>
    public class PaymentChargeDTO
    {
        /// <summary>Gets or sets our donation (sent as ReferenceNumber and in Custom1).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the stored method charged.</summary>
        public PaymentMethodChargeResult Method { get; set; } = new();

        /// <summary>Gets or sets the payer's e-mail, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// The body of POST Payment/Void and Payment/Refund (Admin): a donation of the Admin's organisation, voided or refunded in full.
    /// </summary>
    public class PaymentReversalKeyDTO
    {
        /// <summary>Gets or sets the donation.</summary>
        public int DonationId { get; set; }
    }

    /// <summary>
    /// A void or refund sent to the gateway (IPaymentGateway.ReverseAsync): the kind and the donation with its references and stored method.
    /// </summary>
    public class PaymentReversalRequestDTO
    {
        /// <summary>Gets or sets the kind: 1 Void, 2 Refund.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the donation, its references and the stored method.</summary>
        public PaymentReversalSourceResult Source { get; set; } = new();
    }

    /// <summary>
    /// The claim of a donation for one void or refund (Donor.usp_PaymentRefund_Manage ActionId 3, script 068), made before MattMoney is called.
    /// </summary>
    public class PaymentReversalClaimDTO: PaymentReversalKeyDTO
    {
        /// <summary>Gets or sets the kind: 1 Void, 2 Refund.</summary>
        public int Kind { get; set; }
    }

    /// <summary>
    /// MattMoney's answer that completes a claimed void or refund attempt (Donor.usp_PaymentRefund_Manage ActionId 2, script 068).
    /// </summary>
    public class PaymentReversalSaveDTO
    {
        /// <summary>Gets or sets the claimed attempt (the RefundId of the claim).</summary>
        public int RefundId { get; set; }

        /// <summary>Gets or sets MattMoney's reference of the void or refund, or null when it failed.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets MattMoney's fuzeID of the void or refund, or null.</summary>
        public long? ProviderFuzeId { get; set; }

        /// <summary>Gets or sets MattMoney's statusCode (0 done).</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets MattMoney's statusMessage.</summary>
        public string? StatusMessage { get; set; }
    }

    /// <summary>
    /// The claim of one run of the daily job of the automatic instalments (Donor.usp_Payment_Manage ActionId 3).
    /// </summary>
    public class RecurringChargeQueryDTO
    {
        /// <summary>Gets or sets the day of the run (server clock).</summary>
        public DateTime Today { get; set; }

        /// <summary>Gets or sets the oldest instalment date still charged.</summary>
        public DateTime EarliestDate { get; set; }

        /// <summary>Gets or sets the most instalments claimed.</summary>
        public int BatchSize { get; set; }
    }
}
