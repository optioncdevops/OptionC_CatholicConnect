namespace CatholicConnect.Donor.Infrastructure.Interfaces.Pledge
{
    /// <summary>
    /// Repository interface of the Admin's pledges (Donor.usp_Commitment_Manage, the Admin actions 6 to 9).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by PledgeService; the organisation is always the token's (UserContextData.OrganizationId).
    /// </summary>
    public interface IPledgeRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open item pledges and unpaid money pledges of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab.
        /// Request Flow: PledgeService.GetListAsync() -> IPledgeRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Bounded by the organisation.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Six, two result sets.
        /// Response Details: The page.
        /// </remarks>
        /// <param name="query">Paging, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<PledgeResult>> GetListAsync(PledgeQueryDTO query);

        /// <summary>
        /// Returns one page of the pledge status per item of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledge Status tab.
        /// Request Flow: PledgeService.GetStatusAsync() -> IPledgeRepository.GetStatusAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Bounded by the organisation.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Seven, two result sets.
        /// Response Details: The page.
        /// </remarks>
        /// <param name="query">Paging and the event filter.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<PledgeStatusResult>> GetStatusAsync(PledgeStatusQueryDTO query);

        /// <summary>
        /// Returns the Confirm Donation page of one donor and event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm Donation page.
        /// Request Flow: PledgeService.GetConfirmationAsync() -> IPledgeRepository.GetConfirmationAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Null when the donor has no open pledge of that type on an event of the organisation.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Eight, six result sets.
        /// Response Details: The page, or null.
        /// </remarks>
        /// <param name="query">The donor, the event and the donor type.</param>
        /// <returns>The page, or null.</returns>
        Task<PledgeConfirmationResult?> GetConfirmationAsync(PledgeConfirmationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the received quantities of open pledges in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm of the Confirm Donation page.
        /// Request Flow: PledgeService.ConfirmAsync() -> IPledgeRepository.ConfirmAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran. The procedure checks every pledge and receiver again.
        /// Business Logic: The rows travel as the table type Donor.ReceiptLineList.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Nine.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The event and the received rows.</param>
        /// <returns>The outcome.</returns>
        Task<PledgeConfirmSaveResult> ConfirmAsync(PledgeConfirmDTO input);

        #endregion POST Methods
    }
}
