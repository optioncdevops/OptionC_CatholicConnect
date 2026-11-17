namespace CatholicConnect.Donor.Application.Contracts.Pledge
{
    /// <summary>
    /// Service contract of the Admin's pledges (legacy Pledges, Pledge Status and Confirm Donation; D-A.24).
    /// Acts as the business-logic layer between PledgeController and IPledgeRepository.
    /// </summary>
    public interface IPledgeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open item pledges and unpaid money pledges of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab.
        /// Request Flow: PledgeController.GetList() -> IPledgeService.GetListAsync() -> IPledgeRepository.GetListAsync().
        /// Validation Details: PledgeQueryDTOValidator ran before the action.
        /// Business Logic: Bounded by the organisation.
        /// Repository Interaction: Calls IPledgeRepository.GetListAsync().
        /// Response Details: ResultArgs with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, sort and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(PledgeQueryDTO query);

        /// <summary>
        /// Returns one page of the pledge status per item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledge Status tab.
        /// Request Flow: PledgeController.GetStatus() -> IPledgeService.GetStatusAsync() -> IPledgeRepository.GetStatusAsync().
        /// Validation Details: PledgeStatusQueryDTOValidator ran before the action.
        /// Business Logic: Bounded by the organisation.
        /// Repository Interaction: Calls IPledgeRepository.GetStatusAsync().
        /// Response Details: ResultArgs with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and the event filter.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetStatusAsync(PledgeStatusQueryDTO query);

        /// <summary>
        /// Returns the Confirm Donation page of one donor and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm Donation page.
        /// Request Flow: PledgeController.GetConfirmation() -> IPledgeService.GetConfirmationAsync() -> IPledgeRepository.GetConfirmationAsync().
        /// Validation Details: PledgeConfirmationQueryDTOValidator ran before the action.
        /// Business Logic: Nothing to confirm on an event of the organisation is NotFound.
        /// Repository Interaction: Calls IPledgeRepository.GetConfirmationAsync().
        /// Response Details: ResultArgs with the page, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="query">The donor, the event and the donor type.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetConfirmationAsync(PledgeConfirmationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the received quantities of open pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm of the Confirm Donation page.
        /// Request Flow: PledgeController.Confirm() -> IPledgeService.ConfirmAsync() -> IPledgeRepository.ConfirmAsync().
        /// Validation Details: PledgeConfirmDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer; a failure is never reported as saved.
        /// Repository Interaction: Calls IPledgeRepository.ConfirmAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The event and the received rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ConfirmAsync(PledgeConfirmDTO input);

        #endregion POST Methods
    }
}
