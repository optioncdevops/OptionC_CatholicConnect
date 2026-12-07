namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Organization
{
    /// <summary>
    /// Repository contract of the Payment Settings tab of Edit Organization: dbo.usp_OrganizationPayment_Manage in optionccom_ed (script Optionccom_ed/071) through
    /// IEdDapperHandler. The keys are only written here (encrypted in SQL Server); they are never read back.
    /// </summary>
    public interface IOrganizationPaymentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the payment settings of an organisation (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings tab.
        /// Request Flow: IOrganizationPaymentService.GetOrganizationPaymentAsync() -> IOrganizationPaymentRepository.GetOrganizationPaymentAsync() -> SQL Server (optionccom_ed).
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 2.
        /// Response Details: The settings, or null when the organisation does not exist.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The settings, or null.</returns>
        Task<OrganizationPaymentResult?> GetOrganizationPaymentAsync(int organizationId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of an organisation (the keys encrypted; dbo.MattMoneyDetails mirrored).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Payment Settings tab.
        /// Request Flow: IOrganizationPaymentService.SaveOrganizationPaymentAsync() -> IOrganizationPaymentRepository.SaveOrganizationPaymentAsync() -> SQL Server (optionccom_ed).
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 3 with UserContextData.UserId as the user who saves.
        /// Response Details: The outcome, the organisation and whether it can take payments.
        /// </remarks>
        /// <param name="input">The organisation, the settings and the passphrase.</param>
        /// <returns>The outcome.</returns>
        Task<OrganizationPaymentSaveResult> SaveOrganizationPaymentAsync(OrganizationPaymentSaveDTO input);

        #endregion POST Methods
    }
}
