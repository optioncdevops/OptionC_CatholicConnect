namespace CatholicConnect.Event.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Data access contract of the payment provider keys of an organisation for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Reads the decrypted MattMoney keys of an organisation from dbo.usp_OrganizationPayment_Manage (the same procedure and passphrase as the Donor service).
    /// </summary>
    public interface IPaymentProviderRepository
    {
        /// <summary>
        /// Reads the decrypted keys of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every MattMoney call of a card payment carries them.
        /// Request Flow: MattMoneyPaymentGateway.ChargeCardAsync() -> IPaymentProviderRepository.GetOrganizationKeyAsync() -> dbo.usp_OrganizationPayment_Manage.
        /// Validation Details: None; the organisation comes from the stored event.
        /// Business Logic: Passes the organisation and the passphrase (nvarchar(128)).
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The keys (NULL with another passphrase) and the flags, or null when the organisation has no key.
        /// </remarks>
        /// <param name="query">The organisation and the passphrase.</param>
        /// <returns>The keys, or null.</returns>
        Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query);
    }
}
