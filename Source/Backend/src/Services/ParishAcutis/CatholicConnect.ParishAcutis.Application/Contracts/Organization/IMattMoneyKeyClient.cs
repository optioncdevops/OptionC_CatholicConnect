namespace CatholicConnect.ParishAcutis.Application.Contracts.Organization
{
    /// <summary>
    /// The MattMoney call of the Payment Settings tab of Edit Organization: checks an Organization Key with MattMoney's health check before it is stored (moved from the Donor
    /// service with the Payment Settings, owner decision 2026-12-01).
    /// </summary>
    public interface IMattMoneyKeyClient
    {
        #region POST Methods

        /// <summary>
        /// Checks an Organization Key with MattMoney without moving money.
        /// </summary>
        /// <remarks>
        /// Purpose: A new key is stored only when MattMoney accepts it.
        /// Request Flow: OrganizationPaymentService.SaveOrganizationPaymentAsync() -> IMattMoneyKeyClient.CheckOrganizationKeyAsync() -> POST {MattMoney:BaseUrl}api/FuzeHealthCheck.
        /// Response Details: True when MattMoney answers statusCode 0; false for any other answer. A transport failure or timeout throws.
        /// </remarks>
        /// <param name="orgKey">The Organization Key.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>Whether MattMoney accepted the key.</returns>
        Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default);

        #endregion POST Methods
    }
}
