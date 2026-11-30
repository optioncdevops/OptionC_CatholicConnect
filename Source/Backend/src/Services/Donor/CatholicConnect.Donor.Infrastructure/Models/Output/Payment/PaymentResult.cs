namespace CatholicConnect.Donor.Infrastructure.Models.Output.Payment
{
    /// <summary>
    /// The payment set-up of the organisation given to (result set 3 of Donor.usp_Giving_Manage ActionId 4 and the lists of events, wishlist and
    /// subscriptions), read by IPaymentGateway.CanPay: MattMoney's id of the organisation (dbo.MattMoneyDetails.MMOrganizationId, kept by
    /// Payment Settings, script 065). ProviderUserId is the legacy dbo.UserDetails.MM_UserId the procedures still answer; contract v3 does not use it.
    /// </summary>
    public class PaymentSetupResult
    {
        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation, or null / 0 when it cannot take payments.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the legacy MattMoney id of the donor (not used since contract v3).</summary>
        public int? ProviderUserId { get; set; }
    }

    /// <summary>
    /// The answer of IPaymentGateway.ChargeAsync: the payment status, MattMoney's references and the reason of a rejection.
    /// </summary>
    public class PaymentGatewayResult
    {
        /// <summary>Gets or sets the payment status (1 Processing for an approved bank debit, 2 Rejected, 3 Funded for an approved card).</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets MattMoney's transRefID as text, or empty when no transaction was made.</summary>
        public string ProviderReference { get; set; } = string.Empty;

        /// <summary>Gets or sets MattMoney's fuzeID, or null.</summary>
        public long? ProviderFuzeId { get; set; }

        /// <summary>Gets or sets MattMoney's reason of a rejection, or null.</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// The answer of IPaymentGateway.CreateAccountAsync: MattMoney's tokens of the stored card or bank account, or its refusal.
    /// </summary>
    public class PaymentAccountGatewayResult
    {
        /// <summary>Gets or sets a value indicating whether MattMoney stored the account.</summary>
        public bool IsCreated { get; set; }

        /// <summary>Gets or sets the account token (empty when refused).</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the secondary token, or null.</summary>
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets MattMoney's reason of a refusal, or null.</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// The answer of IPaymentGateway.ReverseAsync (a void or a refund): MattMoney's status code and message and its references.
    /// </summary>
    public class PaymentReversalGatewayResult
    {
        /// <summary>Gets or sets MattMoney's statusCode (0 done, 1 declined, 2 error).</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets MattMoney's statusMessage.</summary>
        public string? StatusMessage { get; set; }

        /// <summary>Gets or sets MattMoney's transRefID of the void or refund as text, or null.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets MattMoney's fuzeID of the void or refund, or null.</summary>
        public long? ProviderFuzeId { get; set; }
    }

    /// <summary>
    /// The answer of Donor.usp_Payment_Manage ActionIds 1 and 2: the outcome (GivingOutcome), the donation and its status and reference after the call.
    /// </summary>
    public class PaymentApplyResult: OutcomeResult
    {
        /// <summary>Gets or sets the donation (0 when the reference is unknown).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the donation's payment status after the call (-1 when the donation is unknown).</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the donation's provider reference, or null.</summary>
        public string? ProviderReference { get; set; }
    }

    /// <summary>
    /// The MattMoney key of an organisation (Donor.usp_PaymentProvider_Manage ActionId 1): read for every partner call and to check a webhook,
    /// never sent to the browser and never logged.
    /// </summary>
    public class PaymentOrganizationKeyResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the decrypted OrgKey, or null when it cannot be decrypted with the configured passphrase.</summary>
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the decrypted AppKey of the organisation's product, or null when none is stored.</summary>
        public string? AppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether a key is stored.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes bank accounts.</summary>
        public bool IsAchEnabled { get; set; }
    }

    /// <summary>
    /// The payment settings of an organisation shown to its Admin (Donor.usp_PaymentProvider_Manage ActionId 2): never the key, only whether one is stored.
    /// </summary>
    public class PaymentSettingsResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation, or null when none was saved.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether an OrgKey is stored.</summary>
        public bool HasOrgKey { get; set; }

        /// <summary>Gets or sets a value indicating whether an AppKey is stored.</summary>
        public bool HasAppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes bank accounts.</summary>
        public bool IsAchEnabled { get; set; }

        /// <summary>Gets or sets when the settings were last saved, or null.</summary>
        public DateTime? SettingsUpdatedOn { get; set; }
    }

    /// <summary>
    /// The answer of Donor.usp_PaymentProvider_Manage ActionId 3: the outcome (GivingOutcome), the organisation and whether it can now take
    /// online payments (a key and a method).
    /// </summary>
    public class PaymentOrganizationSettingsResult: OutcomeResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation can take online payments.</summary>
        public bool CanPay { get; set; }
    }

    /// <summary>
    /// The columns every read of a saved method has: its id, its type and what identifies it to the donor.
    /// </summary>
    public class PaymentMethodBaseResult
    {
        /// <summary>Gets or sets the saved method.</summary>
        public int PaymentMethodId { get; set; }

        /// <summary>Gets or sets the method type: 1 Card, 2 eCheck.</summary>
        public int MethodType { get; set; }

        /// <summary>Gets or sets the last 4 digits of the card or account number.</summary>
        public string Last4 { get; set; } = string.Empty;

        /// <summary>Gets or sets the card type of a card (1 American Express, 2 Discover, 3 MasterCard, 4 Visa), or null.</summary>
        public int? CardType { get; set; }
    }

    /// <summary>
    /// A saved method as the donor sees it (Donor.usp_PaymentMethod_Manage ActionId 5): never the token.
    /// </summary>
    public class PaymentMethodResult: PaymentMethodBaseResult
    {
        /// <summary>Gets or sets the expiry month of a card, or null.</summary>
        public int? ExpirationMonth { get; set; }

        /// <summary>Gets or sets the expiry year of a card, or null.</summary>
        public int? ExpirationYear { get; set; }

        /// <summary>Gets or sets the holder type of a bank account (0 Personal, 1 Business), or null.</summary>
        public int? AchHolderType { get; set; }

        /// <summary>Gets or sets the holder's first name.</summary>
        public string HolderFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's last name.</summary>
        public string HolderLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is the Primary method (charged by Wishlist Pay and the automatic instalments).</summary>
        public bool IsPrimary { get; set; }

        /// <summary>Gets or sets when it was saved.</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// A saved method with its tokens, for a charge (Donor.usp_PaymentMethod_Manage ActionIds 4 and 6). Read on the server only: never put in an
    /// answer to the browser and never logged.
    /// </summary>
    public class PaymentMethodChargeResult: PaymentMethodBaseResult
    {
        /// <summary>Gets or sets the organisation the method belongs to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's account token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets MattMoney's secondary token, or null.</summary>
        public string? TokenSf { get; set; }
    }

    /// <summary>
    /// The answer of Donor.usp_PaymentMethod_Manage ActionIds 1 to 3: the outcome (GivingOutcome), the method and whether it is the Primary one.
    /// </summary>
    public class PaymentMethodSavedResult: OutcomeResult
    {
        /// <summary>Gets or sets the saved method (0 when refused).</summary>
        public int PaymentMethodId { get; set; }

        /// <summary>Gets or sets a value indicating whether it is the Primary method.</summary>
        public bool IsPrimary { get; set; }

        /// <summary>Gets or sets MattMoney's reason when it refused to store the account (set by the service), or null.</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// The payment a MattMoney reference belongs to (Donor.usp_Payment_Manage ActionId 4): the donation, its organisation and whether the reference
    /// is of the sale, a void or a refund.
    /// </summary>
    public class PaymentReferenceResult
    {
        /// <summary>Gets or sets the donation.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the organisation given to (whose OrgKey the webhook must carry).</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the kind of the reference: 0 the sale, 1 a void, 2 a refund.</summary>
        public int Kind { get; set; }
    }

    /// <summary>
    /// A donation of the Admin's organisation that can be voided or refunded (Donor.usp_PaymentRefund_Manage ActionId 1): its amount, status,
    /// MattMoney's references and the stored method. Read on the server only (it holds the token).
    /// </summary>
    public class PaymentReversalSourceResult
    {
        /// <summary>Gets or sets the donation.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the payment status.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the sale's transRefID as text.</summary>
        public string ProviderReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the sale's fuzeID.</summary>
        public long ProviderFuzeId { get; set; }

        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the method type: 1 Card, 2 eCheck.</summary>
        public int MethodType { get; set; }

        /// <summary>Gets or sets MattMoney's account token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets MattMoney's secondary token, or null.</summary>
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the card type of a card, or null.</summary>
        public int? CardType { get; set; }

        /// <summary>Gets or sets a value indicating whether a void or refund already succeeded.</summary>
        public bool HasReversal { get; set; }

        /// <summary>Gets or sets a value indicating whether a void or refund is in progress (a live claim, script 068).</summary>
        public bool IsPending { get; set; }
    }

    /// <summary>
    /// What the Admin may do with one donation (GET Payment/GetReversal): its amount, status and method, and whether a void or a refund applies.
    /// Built by the service from PaymentReversalSourceResult; never the token or MattMoney's references.
    /// </summary>
    public class PaymentReversalStateResult
    {
        /// <summary>Gets or sets the donation.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the amount (a void or refund is always the full amount).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the payment status.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the method type: 1 Card, 2 eCheck.</summary>
        public int MethodType { get; set; }

        /// <summary>Gets or sets a value indicating whether a void or refund already succeeded.</summary>
        public bool HasReversal { get; set; }

        /// <summary>Gets or sets a value indicating whether a void or refund is in progress (then neither may be asked).</summary>
        public bool IsPending { get; set; }

        /// <summary>Gets or sets a value indicating whether a void may be asked (not reversed; New, Processing or Funded).</summary>
        public bool CanVoid { get; set; }

        /// <summary>Gets or sets a value indicating whether a refund may be asked (not reversed; Funded).</summary>
        public bool CanRefund { get; set; }
    }

    /// <summary>
    /// The answer of Donor.usp_PaymentRefund_Manage ActionIds 2 and 3 and of POST Payment/Void and Payment/Refund: the outcome, the attempt,
    /// the donation's status after it and MattMoney's message.
    /// </summary>
    public class PaymentReversalResult: OutcomeResult
    {
        /// <summary>Gets or sets the recorded attempt.</summary>
        public int RefundId { get; set; }

        /// <summary>Gets or sets the donation's status after the attempt.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets MattMoney's message of the attempt (set by the service).</summary>
        public string? ProviderMessage { get; set; }
    }

    /// <summary>
    /// A due automatic instalment claimed by the daily job (Donor.usp_Payment_Manage ActionId 3).
    /// </summary>
    public class DueInstalmentResult
    {
        /// <summary>Gets or sets the instalment (a Donor.Donations row).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the donor (whose Primary method of the organisation is charged).</summary>
        public int DonorId { get; set; }
    }

    /// <summary>
    /// The counts of one run of the daily job (logged): claimed, applied and failed instalments.
    /// </summary>
    public class RecurringChargeResult
    {
        /// <summary>Gets or sets the instalments claimed.</summary>
        public int Claimed { get; set; }

        /// <summary>Gets or sets the instalments charged and applied.</summary>
        public int Charged { get; set; }

        /// <summary>Gets or sets the instalments whose call or apply failed.</summary>
        public int Failed { get; set; }
    }
}
