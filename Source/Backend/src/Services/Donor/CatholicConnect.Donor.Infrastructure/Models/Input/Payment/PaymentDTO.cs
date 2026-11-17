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

        /// <summary>Gets or sets the new status: 0 New, 1 Processing, 2 Rejected, 3 Funded, 5 Reversal or 6 Disputed.</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the provider's reason of a rejection (at most 250 characters).</summary>
        public string? FailedReason { get; set; }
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
    }
}
