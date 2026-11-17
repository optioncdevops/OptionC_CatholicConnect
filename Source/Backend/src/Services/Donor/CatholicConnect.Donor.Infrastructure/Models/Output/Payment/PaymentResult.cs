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
}
