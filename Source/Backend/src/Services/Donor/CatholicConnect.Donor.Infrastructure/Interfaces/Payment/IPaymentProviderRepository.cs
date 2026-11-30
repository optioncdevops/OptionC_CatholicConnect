namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository contract of the MattMoney set-up of organisations (Donor.usp_PaymentProvider_Manage, script 065): the decrypted OrgKey for a
    /// provider call or a webhook check, and the Payment Settings of an Admin.
    /// </summary>
    public interface IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the decrypted OrgKey of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every MattMoney call carries it; a webhook must carry it in Custom1.
        /// Request Flow: MattMoneyPaymentGateway / PaymentService -> IPaymentProviderRepository.GetOrganizationKeyAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 1.
        /// Response Details: The key and the flags, or null when the organisation has no key.
        /// </remarks>
        /// <param name="query">The organisation and the passphrase.</param>
        /// <returns>The key, or null.</returns>
        Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query);

        /// <summary>
        /// Reads the Payment Settings of the signed-in Admin's organisation (never the key).
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Settings page.
        /// Request Flow: PaymentSettingsService.GetSettingsAsync() -> IPaymentProviderRepository.GetSettingsAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 2 with UserContextData.OrganizationId.
        /// Response Details: The settings, or null when the organisation does not exist.
        /// </remarks>
        /// <returns>The settings, or null.</returns>
        Task<PaymentSettingsResult?> GetSettingsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the Payment Settings of an organisation (the key encrypted; dbo.MattMoneyDetails mirrored).
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin enters MattMoney's id and OrgKey after MattMoney registered the organisation.
        /// Request Flow: PaymentSettingsService.SaveSettingsAsync() -> IPaymentProviderRepository.SaveSettingsAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 3 with UserContextData.UserId as the registering user.
        /// Response Details: The outcome, the organisation and whether it can take payments.
        /// </remarks>
        /// <param name="input">The organisation, the settings and the passphrase.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentOrganizationSettingsResult> SaveSettingsAsync(PaymentSettingsSaveDTO input);

        #endregion POST Methods
    }
}
