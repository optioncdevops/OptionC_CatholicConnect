namespace CatholicConnect.Donor.Infrastructure.Models.Output.Payment
{
    /// <summary>
    /// The payment set-up of the organisation given to and of the signed-in donor (Donor.usp_Giving_Manage ActionId 4, result set 3), read by
    /// IPaymentGateway.CanPay: the provider's organisation id (dbo.MattMoneyDetails.MMOrganizationId of the event's organisation, not the
    /// token's, legacy defect 14) and the donor's provider account (dbo.UserDetails.MM_UserId). The merchant ids are never read.
    /// </summary>
    public class PaymentSetupResult
    {
        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the provider's id of the organisation, or null when it has no set-up.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the provider's id of the donor's account, or null when the donor has none.</summary>
        public int? ProviderUserId { get; set; }
    }

    /// <summary>
    /// The provider-neutral answer of IPaymentGateway.StartPaymentAsync / ChargeStoredMethodAsync: the payment status, the provider's reference,
    /// the address of the provider's page when the donor must confirm there, and the reason of a rejection.
    /// </summary>
    public class PaymentGatewayResult
    {
        /// <summary>Gets or sets the payment status (0 New, 1 Processing, 2 Rejected, 3 Funded, 7 Pending while the donor is redirected).</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the provider's transaction reference.</summary>
        public string ProviderReference { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider's page the donor confirms the payment on, or null (the stub never redirects).</summary>
        public string? RedirectUrl { get; set; }

        /// <summary>Gets or sets the provider's reason of a rejection, or null.</summary>
        public string? FailedReason { get; set; }
    }

    /// <summary>
    /// The answer of Donor.usp_Payment_Manage (script 019): the outcome (GivingOutcome), the donation and its status and reference after the call.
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
    /// The MattMoney key of an organisation (Donor.usp_PaymentProvider_Manage ActionId 1): read by MattMoneyPaymentGateway for every partner call,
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

        /// <summary>Gets or sets a value indicating whether MattMoney has activated the organisation.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes bank accounts.</summary>
        public bool IsAchEnabled { get; set; }

        /// <summary>Gets or sets the caller's MattMoney id when the key was read for the caller (CallerMustBeMember), else null.</summary>
        public int? ProviderUserId { get; set; }
    }

    /// <summary>
    /// The details of an organisation sent to MattMoney's MMUpdateOrgDetails (Donor.usp_PaymentProvider_Manage ActionId 2, result set 2).
    /// </summary>
    public class PaymentRegistrationResult
    {
        /// <summary>Gets or sets the organisation (PartnerOrganizationId).</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the street address.</summary>
        public string? Address { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state.</summary>
        public string? State { get; set; }

        /// <summary>Gets or sets the postal code.</summary>
        public string? Zip { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the main phone.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets MattMoney's id when the organisation is already registered, else null.</summary>
        public int? ProviderOrganizationId { get; set; }
    }

    /// <summary>
    /// The registration details read for MMUpdateOrgDetails (Donor.usp_PaymentProvider_Manage ActionId 2): Found 0 none, 1 found, 2 an OptionC
    /// school (never takes payments), and the details when found.
    /// </summary>
    public class PaymentRegistrationLookupResult
    {
        /// <summary>Gets or sets the lookup code: 0 none, 1 found, 2 an OptionC school.</summary>
        public int Found { get; set; }

        /// <summary>Gets or sets the details, or null.</summary>
        public PaymentRegistrationResult? Organization { get; set; }
    }

    /// <summary>
    /// The answer of IPaymentGateway.RegisterOrganizationAsync: MattMoney's id of the organisation and its OrgKey (returned once), or the refusal.
    /// </summary>
    public class PaymentRegistrationGatewayResult
    {
        /// <summary>Gets or sets a value indicating whether the provider registered the organisation.</summary>
        public bool IsRegistered { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the OrgKey (stored encrypted; never logged or sent to the browser).</summary>
        public string OrgKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of POST PaymentAccount/RegisterOrganization: the organisation and MattMoney's id (the OrgKey never leaves the server).
    /// </summary>
    public class PaymentRegistrationSavedResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int ProviderOrganizationId { get; set; }
    }

    /// <summary>
    /// The answer of Donor.usp_PaymentProvider_Manage ActionIds 3 and 4: the outcome (GivingOutcome), the organisation and, for the settings push,
    /// whether it can now take online payments.
    /// </summary>
    public class PaymentOrganizationSettingsResult: OutcomeResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation can take online payments (active, a method enabled and a key stored).</summary>
        public bool CanPay { get; set; }
    }

    /// <summary>
    /// The answer of POST PaymentAccount/StartSetup: the hosted page the browser opens (full page), or null when the provider has none (the stub).
    /// </summary>
    public class PaymentAccountSetupResult
    {
        /// <summary>Gets or sets the address of the hosted page (ProfileUrl), or null.</summary>
        public string? RedirectUrl { get; set; }
    }

    /// <summary>
    /// The answer of POST PaymentAccount/Return for the return page: the donation (0 for a set-up), its status after the return, and whether the
    /// payer's MattMoney account was stored.
    /// </summary>
    public class PaymentReturnResult
    {
        /// <summary>Gets or sets the donation (0 for an account set-up only).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the donation's status after the return (-1 for a set-up); final only after the signed callback.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets a value indicating whether the payer's MattMoney account is stored.</summary>
        public bool HasPaymentAccount { get; set; }
    }

    /// <summary>
    /// A due automatic instalment claimed by the daily job (Donor.usp_Payment_Manage ActionId 4).
    /// </summary>
    public class DueInstalmentResult
    {
        /// <summary>Gets or sets the instalment (a Donor.Donations row).</summary>
        public int DonationId { get; set; }

        /// <summary>Gets or sets the amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the organisation given to.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets MattMoney's id of the organisation.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the donor's MattMoney id.</summary>
        public int? ProviderUserId { get; set; }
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

        /// <summary>Gets or sets the instalments whose call or apply failed (retried the next day).</summary>
        public int Failed { get; set; }
    }
}
