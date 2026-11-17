namespace CatholicConnect.Donor.Application.Contracts.Commitment
{
    /// <summary>
    /// Service contract of the signed-in donor's pledges (legacy My Commitments and the in-kind panel of Make Donation; D-A.28, D-A.32).
    /// Acts as the business-logic layer between CommitmentController and ICommitmentRepository.
    /// </summary>
    public interface ICommitmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's open item pledges and unpaid money pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: My Commitments.
        /// Request Flow: CommitmentController.GetMine() -> ICommitmentService.GetMineAsync() -> ICommitmentRepository.GetMineAsync().
        /// Validation Details: CommitmentQueryDTOValidator ran before the action.
        /// Business Logic: Bounded by the caller.
        /// Repository Interaction: Calls ICommitmentRepository.GetMineAsync().
        /// Response Details: ResultArgs with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetMineAsync(CommitmentQueryDTO query);

        /// <summary>
        /// Returns the events the caller can pledge to.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of the pledge page.
        /// Request Flow: CommitmentController.GetEventPicker() -> ICommitmentService.GetEventPickerAsync() -> ICommitmentRepository.GetEventPickerAsync().
        /// Validation Details: None.
        /// Business Logic: The fund-raising, not-deleted events of the caller's organisations.
        /// Repository Interaction: Calls ICommitmentRepository.GetEventPickerAsync().
        /// Response Details: ResultArgs with the events, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        Task<ResultArgs> GetEventPickerAsync();

        /// <summary>
        /// Returns the pledge form of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: The item grid of the pledge page.
        /// Request Flow: CommitmentController.GetPledgeForm() -> ICommitmentService.GetPledgeFormAsync() -> ICommitmentRepository.GetPledgeFormAsync().
        /// Validation Details: None.
        /// Business Logic: An event the caller cannot pledge to is NotFound.
        /// Repository Interaction: Calls ICommitmentRepository.GetPledgeFormAsync().
        /// Response Details: ResultArgs with the form, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the form.</returns>
        Task<ResultArgs> GetPledgeFormAsync(int eventId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the caller's pledges of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Commitment.
        /// Request Flow: CommitmentController.SavePledges() -> ICommitmentService.SavePledgesAsync() -> ICommitmentRepository.SavePledgesAsync().
        /// Validation Details: PledgeSaveDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer; a failure is never reported as saved.
        /// Repository Interaction: Calls ICommitmentRepository.SavePledgesAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The event, the donor type, the group and the lines.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePledgesAsync(PledgeSaveDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the caller's own pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Commitments.
        /// Request Flow: CommitmentController.DeleteMine() -> ICommitmentService.DeleteMineAsync() -> ICommitmentRepository.DeleteMineAsync().
        /// Validation Details: CommitmentDeleteDTOValidator ran before the action.
        /// Business Logic: Another donor's pledge is NotFound; a paid money pledge is UnprocessableEntity.
        /// Repository Interaction: Calls ICommitmentRepository.DeleteMineAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The item pledge or the money pledge.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMineAsync(CommitmentDeleteDTO input);

        #endregion DELETE Methods
    }
}
