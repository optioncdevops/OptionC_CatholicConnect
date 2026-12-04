namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository contract of the MattMoney keys of organisations (dbo.usp_OrganizationPayment_Manage, script 071): the decrypted OrgKey and AppKey for a
    /// provider call or a webhook check. The keys are entered in the Acutis portal (Edit Organization > Payment Settings, owner decision 2026-12-01);
    /// Donor only reads them.
    /// </summary>
    public interface IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the decrypted keys of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every MattMoney call carries them; a webhook must carry the OrgKey in Custom1.
        /// Request Flow: MattMoneyPaymentGateway / PaymentService -> IPaymentProviderRepository.GetOrganizationKeyAsync() -> dbo.usp_OrganizationPayment_Manage.
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 1.
        /// Response Details: The keys and the flags, or null when the organisation has no OrgKey.
        /// </remarks>
        /// <param name="query">The organisation and the passphrase.</param>
        /// <returns>The keys, or null.</returns>
        Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query);

        #endregion GET Methods
    }
}
