namespace CatholicConnect.Donor.Application.Contracts.Donation
{
    /// <summary>
    /// Service contract of the Donation Details lists, the cheque approve / reject, the single donor donations view and the group donations
    /// dialog of the Admin (D-A.22, D-A.26, the group donations modal of phase 1).
    /// Acts as the business-logic layer between DonationController and IDonationRepository.
    /// </summary>
    public interface IDonationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the paid online donations summed per donor (or group and member) and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Online Cash tab.
        /// Request Flow: DonationController.GetOnline() -> IDonationService.GetOnlineAsync() -> IDonationRepository.GetOnlineAsync().
        /// Validation Details: DonationQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IDonationRepository.GetOnlineAsync().
        /// Response Details: ResultArgs with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetOnlineAsync(DonationQueryDTO query);

        /// <summary>
        /// Returns the paid online donations of one row of the online list and their Grand Total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donation History dialog.
        /// Request Flow: DonationController.GetOnlineHistory() -> IDonationService.GetOnlineHistoryAsync() -> IDonationRepository.GetOnlineHistoryAsync().
        /// Validation Details: DonationHistoryQueryDTOValidator ran before the action.
        /// Business Logic: The Grand Total is summed in decimal.
        /// Repository Interaction: Calls IDonationRepository.GetOnlineHistoryAsync().
        /// Response Details: ResultArgs with an OnlineHistoryResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">The row and the date filter.</param>
        /// <returns>ResultArgs with the donations.</returns>
        Task<ResultArgs> GetOnlineHistoryAsync(DonationHistoryQueryDTO query);

        /// <summary>
        /// Returns one page of the in-hand cash donations, gift lines and approved cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Hand Cash / Gifts tab.
        /// Request Flow: DonationController.GetInHand() -> IDonationService.GetInHandAsync() -> IDonationRepository.GetInHandAsync().
        /// Validation Details: DonationQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IDonationRepository.GetInHandAsync().
        /// Response Details: ResultArgs with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetInHandAsync(DonationQueryDTO query);

        /// <summary>
        /// Returns one page of the cheques of any status.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checks Cleared tab.
        /// Request Flow: DonationController.GetCheques() -> IDonationService.GetChequesAsync() -> IDonationRepository.GetChequesAsync().
        /// Validation Details: DonationQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IDonationRepository.GetChequesAsync().
        /// Response Details: ResultArgs with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetChequesAsync(DonationQueryDTO query);

        /// <summary>
        /// Returns the donor block and one page of the donations of a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The single donor donations view.
        /// Request Flow: DonationController.GetDonorDonations() -> IDonationService.GetDonorDonationsAsync() -> IDonationRepository.GetDonorDonationsAsync().
        /// Validation Details: DonorDonationQueryDTOValidator ran before the action.
        /// Business Logic: A donor who is not a member of the organisation is NotFound.
        /// Repository Interaction: Calls IDonationRepository.GetDonorDonationsAsync().
        /// Response Details: ResultArgs with the view, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="query">The donor and paging.</param>
        /// <returns>ResultArgs with the view.</returns>
        Task<ResultArgs> GetDonorDonationsAsync(DonorDonationQueryDTO query);

        /// <summary>
        /// Returns one page of the donations made for a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group donations dialog of the Group Donors tab.
        /// Request Flow: DonationController.GetGroupDonations() -> IDonationService.GetGroupDonationsAsync() -> IDonationRepository.GetGroupDonationsAsync().
        /// Validation Details: GroupDonationQueryDTOValidator ran before the action.
        /// Business Logic: A group that is not one of the organisation's is NotFound.
        /// Repository Interaction: Calls IDonationRepository.GetGroupDonationsAsync().
        /// Response Details: ResultArgs with the page, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="query">The group and paging.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetGroupDonationsAsync(GroupDonationQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a Submitted cheque of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The approve and reject actions of the Checks Cleared tab.
        /// Request Flow: DonationController.SetChequeStatus() -> IDonationService.SetChequeStatusAsync() -> IDonationRepository.SetChequeStatusAsync().
        /// Validation Details: ChequeStatusDTOValidator ran before the action (a reject needs a reason).
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IDonationRepository.SetChequeStatusAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The cheque, the decision and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetChequeStatusAsync(ChequeStatusDTO input);

        #endregion PUT Methods
    }
}
