namespace CatholicConnect.Donor.Infrastructure.Interfaces.Commitment
{
    /// <summary>
    /// Repository interface of the signed-in donor's pledges (Donor.usp_Commitment_Manage, the donor actions 1 to 5).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by CommitmentService; the donor is always the token's user (UserContextData.UserId).
    /// </summary>
    public interface ICommitmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's open item pledges and unpaid money pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: My Commitments.
        /// Request Flow: CommitmentService.GetMineAsync() -> ICommitmentRepository.GetMineAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Bounded by the caller.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page.
        /// </remarks>
        /// <param name="query">Paging and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<CommitmentResult>> GetMineAsync(CommitmentQueryDTO query);

        /// <summary>
        /// Returns the fund-raising, not-deleted events of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of the pledge page.
        /// Request Flow: CommitmentService.GetEventPickerAsync() -> ICommitmentRepository.GetEventPickerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Bounded by the caller's organisations.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Two.
        /// Response Details: The events, newest start first.
        /// </remarks>
        /// <returns>The events.</returns>
        Task<List<CommitmentEventResult>> GetEventPickerAsync();

        /// <summary>
        /// Returns the pledge form of one event of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The item grid of the pledge page.
        /// Request Flow: CommitmentService.GetPledgeFormAsync() -> ICommitmentRepository.GetPledgeFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Null when the event is not a fund-raising, not-deleted event of one of the caller's organisations.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Four, four result sets.
        /// Response Details: The form, or null.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The form, or null.</returns>
        Task<PledgeFormResult?> GetPledgeFormAsync(int eventId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the caller's pledges of one event in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Commitment of the pledge page.
        /// Request Flow: CommitmentService.SavePledgesAsync() -> ICommitmentRepository.SavePledgesAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran. The procedure checks every reference again.
        /// Business Logic: The lines travel as the table type Donor.PledgeLineList with their item ids.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The event, the donor type, the group and the lines.</param>
        /// <returns>The outcome.</returns>
        Task<CommitmentSaveResult> SavePledgesAsync(PledgeSaveDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the caller's own pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Commitments.
        /// Request Flow: CommitmentService.DeleteMineAsync() -> ICommitmentRepository.DeleteMineAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: An open item pledge is removed; an unpaid money pledge is marked deleted.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId DefaultNumber.Three.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The item pledge or the money pledge.</param>
        /// <returns>The outcome.</returns>
        Task<CommitmentDeleteResult> DeleteMineAsync(CommitmentDeleteDTO input);

        #endregion DELETE Methods
    }
}
