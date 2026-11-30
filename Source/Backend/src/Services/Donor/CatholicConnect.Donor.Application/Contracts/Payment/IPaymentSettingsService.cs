namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// Service contract of the Payment Settings of an Admin's organisation (contract v3, Parties and keys): MattMoney's id, the OrgKey MattMoney
    /// issued when it registered the organisation by hand, and the methods the organisation takes.
    /// </summary>
    public interface IPaymentSettingsService
    {
        #region GET Methods

        /// <summary>
        /// Reads the Payment Settings of the signed-in Admin's organisation (never the key).
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Settings page.
        /// Request Flow: PaymentSettingsController.Get() -> IPaymentSettingsService.GetSettingsAsync() -> IPaymentProviderRepository.
        /// Validation Details: None.
        /// Business Logic: The organisation is the token's.
        /// Repository Interaction: IPaymentProviderRepository.GetSettingsAsync().
        /// Response Details: ResultArgs with the PaymentSettingsResult.
        /// </remarks>
        /// <returns>ResultArgs with the settings.</returns>
        Task<ResultArgs> GetSettingsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the Payment Settings of the signed-in Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin enters MattMoney's id and the OrgKey and chooses the methods.
        /// Request Flow: PaymentSettingsController.Save() -> IPaymentSettingsService.SaveSettingsAsync() -> IPaymentGateway, IPaymentProviderRepository.
        /// Validation Details: PaymentSettingsDTOValidator ran before the action.
        /// Business Logic: A new key must be accepted by MattMoney; the key is stored encrypted.
        /// Repository Interaction: IPaymentProviderRepository.SaveSettingsAsync().
        /// Response Details: ResultArgs with the PaymentOrganizationSettingsResult.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSettingsAsync(PaymentSettingsDTO input);

        #endregion POST Methods
    }
}
