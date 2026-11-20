namespace CatholicConnect.Donor.Infrastructure.Models.Input.Payment
{
    /// <summary>
    /// The body of a signed provider callback (POST Payment/Callback; legacy api/UpdatePaymentStatus took ACHTransactionRefId, FuzeId and any
    /// PaymentStatus, unsigned): the provider's reference of the payment, its new status and, for a rejection, the reason. Provider-neutral.
    /// </summary>
    public class PaymentCallbackDTO
    {
        /// <summary>Gets or sets the provider's transaction reference (the one the gateway answered when the payment started).</summary>
        public string ProviderReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the new status: 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled (a void), 5 Reversal or 6 Disputed.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the provider's reason of a rejection (at most 250 characters).</summary>
        public string? FailedReason { get; set; }

        /// <summary>Gets or sets MattMoney's echo of our donation id (contract v2 section 4), or 0: used to find the donation when no donation has the reference yet.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets MattMoney's echo of our payer id (contract v2 section 4; 0 for an MMAutoPayment result): the donation found by PaymentId must be this user's.</summary>
        public int PartnerUserId { get; set; }
    }

    /// <summary>
    /// A gateway result applied to one donation the API has just saved (Donor.usp_Payment_Manage ActionId 1): the callback fields plus the
    /// donation. Built by the service from IPaymentGateway's answer, never bound from a request.
    /// </summary>
    public class PaymentApplyDTO: PaymentCallbackDTO
    {
        /// <summary>Gets or sets the donation.</summary>
        public int DonationId { get; set; }
    }

    /// <summary>
    /// A payment request to the gateway (IPaymentGateway.StartPaymentAsync and ChargeStoredMethodAsync): our donation, its amount, the
    /// organisation given to and the provider ids read from the database. Provider-neutral; never card or bank data (PHASE.md 1.1 Q5).
    /// </summary>
    public class PaymentRequestDTO
    {
        /// <summary>Gets or sets our donation (Donor.Donations.DonationId), sent to the provider as the payment id.</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the provider's id of that organisation (dbo.MattMoneyDetails.MMOrganizationId), or null.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the provider's id of the donor's account (dbo.UserDetails.MM_UserId), or null.</summary>
        public int? ProviderUserId { get; set; }

        /// <summary>Gets or sets our id of the payer (dbo.UserDetails.UserId, from UserContextData), sent as PartnerUserId; 0 for the daily job.</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the payer's e-mail (from UserContextData), sent to the hosted page.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's first name (from UserContextData).</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's last name (from UserContextData).</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the account is kept for later automatic charges (a schedule, or an account set-up).</summary>
        public bool IsRecurring { get; set; }

        /// <summary>Gets or sets a value indicating whether the payer adds or changes the saved account on the hosted page.</summary>
        public bool IsChangeAccount { get; set; }
    }

    /// <summary>
    /// The body of POST PaymentAccount/StartSetup: the organisation whose MattMoney set-up opens the hosted page to add or change the caller's
    /// saved account (contract 1 with PaymentId 0 and Amount 0). The caller must be an accepted member of the organisation.
    /// </summary>
    public class PaymentAccountSetupDTO
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// The query of the hosted-page return (contract 2) as the donor app read it from its address and posts it to POST PaymentAccount/Return,
    /// unchanged: the values are signed by MattMoney, so TotalAmount and RefId are kept as the text that was signed.
    /// </summary>
    public class PaymentReturnDTO
    {
        /// <summary>Gets or sets our donation (0 for an account set-up only).</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets our payer id as sent in MMAccessToken and echoed by MattMoney (contract v2 section 2); must be the signed-in user.</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the payer's MattMoney id.</summary>
        public int MMUserId { get; set; }

        /// <summary>Gets or sets MattMoney's result: 0 success, 1 declined or cancelled, 2 error.</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets MattMoney's transaction reference (TransRefID), empty for a set-up, a decline or a cancellation.</summary>
        public string? RefId { get; set; }

        /// <summary>Gets or sets the charged total as MattMoney wrote it (signed text).</summary>
        public string? TotalAmount { get; set; }

        /// <summary>Gets or sets the account type: 4 card, 5 eCheck (informative; not signed).</summary>
        public int? AccountType { get; set; }

        /// <summary>Gets or sets the payment status the page saw (informative; not signed, never applied).</summary>
        public int? PaymentStatus { get; set; }

        /// <summary>Gets or sets the signing time, in unix seconds.</summary>
        public long T { get; set; }

        /// <summary>Gets or sets the signature: hex(HMAC-SHA256(callback secret, "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}")) (contract v2).</summary>
        public string Sig { get; set; } = string.Empty;
    }

    /// <summary>
    /// A verified hosted-page return applied for the caller (Donor.usp_Payment_Manage ActionId 3). Built by the service, never bound from a request.
    /// </summary>
    public class PaymentReturnApplyDTO
    {
        /// <summary>Gets or sets the donation (0 for an account set-up only).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the payer's MattMoney id to store on the caller, or 0.</summary>
        public int ProviderUserId { get; set; }

        /// <summary>Gets or sets MattMoney's transaction reference to store on the donation, or null.</summary>
        public string? ProviderReference { get; set; }

        /// <summary>Gets or sets Rejected (2) when the page declined or was cancelled without a transaction, else null.</summary>
        public int? PaymentStatusId { get; set; }

        /// <summary>Gets or sets the reason stored with Rejected, or null.</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// The organisation a key is read for (Donor.usp_PaymentProvider_Manage ActionId 1), with the passphrase from the settings.
    /// </summary>
    public class PaymentOrganizationKeyQueryDTO
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in caller must be an accepted member of the organisation.</summary>
        public bool CallerMustBeMember { get; set; }

        /// <summary>Gets or sets the passphrase of the OrgKeys (MattMoney:OrgKeyEncryptionKey).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST PaymentAccount/RegisterOrganization (SuperAdmin): the organisation to register with MattMoney (contract 6, MMUpdateOrgDetails).
    /// </summary>
    public class PaymentOrganizationRegisterDTO
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// A registration answer stored for an organisation (Donor.usp_PaymentProvider_Manage ActionId 3): the provider id and the OrgKey, encrypted
    /// by the procedure. Built by the service, never bound from a request.
    /// </summary>
    public class PaymentRegistrationSaveDTO
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the OrgKey (never logged).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the passphrase of the OrgKeys (MattMoney:OrgKeyEncryptionKey).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of the signed settings push POST Payment/OrganizationSettings (contract 6; legacy anonymous api/MattMoneySettings).
    /// </summary>
    public class PaymentOrganizationSettingsDTO
    {
        /// <summary>Gets or sets our organisation id (PartnerOrganizationId).</summary>
        public int PartnerOrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int MMOrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether MattMoney has activated the organisation.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes bank accounts (eCheck / ACH).</summary>
        public bool IsAchEnabled { get; set; }
    }

    /// <summary>
    /// The claim of one run of the daily job of the automatic instalments (Donor.usp_Payment_Manage ActionId 4).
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
