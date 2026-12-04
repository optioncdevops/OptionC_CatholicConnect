namespace CatholicConnect.ParishAcutis.Application.Contracts.Organization
{
    /// <summary>
    /// Service contract of the Payment Settings tab of Edit Organization (owner decision 2026-12-01: the MattMoney payment settings of the Donor and Event organisations are
    /// entered in the Acutis portal, no longer on Donor's Payment Settings page). The organisation is the one chosen on the screen; the right is feature 14 (Organizations).
    /// </summary>
    public interface IOrganizationPaymentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings of an organisation (never a key, only whether one is stored).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings tab.
        /// Request Flow: OrganizationPaymentController.GetOrganizationPayment() -> IOrganizationPaymentService.GetOrganizationPaymentAsync() -> IOrganizationPaymentRepository.
        /// Response Details: Success with the settings; UnAuthorized; BadRequest; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs with the settings.</returns>
        Task<ResultArgs> GetOrganizationPaymentAsync(int organizationId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of an organisation: MattMoney's id, the keys (a new Organization Key checked with MattMoney first) and the methods.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Payment Settings tab.
        /// Request Flow: OrganizationPaymentController.SaveOrganizationPayment() -> IOrganizationPaymentService.SaveOrganizationPaymentAsync() -> IMattMoneyKeyClient and
        /// IOrganizationPaymentRepository.
        /// Response Details: Created "Saved Successfully." with CanPay; Conflict; UnprocessableEntity; NotFound; UnAuthorized; 503; InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation and its settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveOrganizationPaymentAsync(OrganizationPaymentDTO input);

        #endregion POST Methods
    }
}
