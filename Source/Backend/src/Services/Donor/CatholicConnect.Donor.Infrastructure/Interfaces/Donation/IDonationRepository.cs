namespace CatholicConnect.Donor.Infrastructure.Interfaces.Donation
{
    /// <summary>
    /// Repository interface of the donation lists, the cheque status, the single donor view and the group donations of the Admin
    /// (Donor.usp_Donation_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by DonationService; the organisation and the user always come from the token (UserContextData).
    /// </summary>
    public interface IDonationRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the paid online donations summed per donor (or group and member) and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Online Cash tab.
        /// Request Flow: DonationService.GetOnlineAsync() -> IDonationRepository.GetOnlineAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The filters as given.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.Two, two result sets.
        /// Response Details: The page, the total count and the total amount.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<OnlineDonationResult>> GetOnlineAsync(DonationQueryDTO query);

        /// <summary>
        /// Returns the paid online donations of one row of the online list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donation History dialog.
        /// Request Flow: DonationService.GetOnlineHistoryAsync() -> IDonationRepository.GetOnlineHistoryAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Bounded by one donor and event, returned whole, oldest first.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.Three.
        /// Response Details: The donations.
        /// </remarks>
        /// <param name="query">The row and the date filter.</param>
        /// <returns>The donations.</returns>
        Task<List<OnlineHistoryItemResult>> GetOnlineHistoryAsync(DonationHistoryQueryDTO query);

        /// <summary>
        /// Returns one page of the in-hand cash donations, gift lines and approved cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Hand Cash / Gifts tab.
        /// Request Flow: DonationService.GetInHandAsync() -> IDonationRepository.GetInHandAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The filters as given.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.Four, two result sets.
        /// Response Details: The page, the total count and the total amount.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<InHandDonationResult>> GetInHandAsync(DonationQueryDTO query);

        /// <summary>
        /// Returns one page of the cheques of any status.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checks Cleared tab.
        /// Request Flow: DonationService.GetChequesAsync() -> IDonationRepository.GetChequesAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The filters as given.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page, the total count and the total amount.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<ChequeResult>> GetChequesAsync(DonationQueryDTO query);

        /// <summary>
        /// Returns the donor block and one page of the donations of a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The single donor donations view.
        /// Request Flow: DonationService.GetDonorDonationsAsync() -> IDonationRepository.GetDonorDonationsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Null when the donor is not a member of the organisation.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.Six, four result sets.
        /// Response Details: The view, or null.
        /// </remarks>
        /// <param name="query">The donor and paging.</param>
        /// <returns>The view, or null.</returns>
        Task<DonorDonationsResult?> GetDonorDonationsAsync(DonorDonationQueryDTO query);

        /// <summary>
        /// Returns one page of the donations made for a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group donations dialog of the Group Donors tab.
        /// Request Flow: DonationService.GetGroupDonationsAsync() -> IDonationRepository.GetGroupDonationsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Null when the group is not one of the organisation's.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.Seven, three result sets.
        /// Response Details: The page, or null.
        /// </remarks>
        /// <param name="query">The group and paging.</param>
        /// <returns>The page, or null.</returns>
        Task<DonationPagedResult<DonationRowResult>?> GetGroupDonationsAsync(GroupDonationQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a Submitted cheque of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The approve and reject actions of the Checks Cleared tab.
        /// Request Flow: DonationService.SetChequeStatusAsync() -> IDonationRepository.SetChequeStatusAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: One transaction in the procedure; only a Submitted cheque changes.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome row (Outcome, ChequeId).
        /// </remarks>
        /// <param name="input">The cheque, the decision and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<ChequeStatusSaveResult> SetChequeStatusAsync(ChequeStatusDTO input);

        #endregion PUT Methods
    }
}
