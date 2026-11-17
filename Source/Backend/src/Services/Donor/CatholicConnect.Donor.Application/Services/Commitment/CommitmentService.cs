namespace CatholicConnect.Donor.Application.Services.Commitment
{
    /// <summary>
    /// Business-logic implementation of ICommitmentService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls ICommitmentRepository, maps the outcome codes of Donor.usp_Commitment_Manage (DonationOutcome) to a status and a catalog message,
    ///   and owns every ResultArgs. The donor is always the token's user; another donor's pledge is NotFound (legacy defect 1). A failed save is
    ///   never reported as saved.
    /// </summary>
    public class CommitmentService(ICommitmentRepository repository, UserContextData userContext, ILogger<CommitmentService> logger): ICommitmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's open item pledges and unpaid money pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: My Commitments (legacy get-commitment-details; the donor id came from the query string).
        /// Request Flow: CommitmentController.GetMine() -> CommitmentService.GetMineAsync() -> ICommitmentRepository.GetMineAsync().
        /// Validation Details: CommitmentQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success.
        /// Repository Interaction: Calls ICommitmentRepository.GetMineAsync() (Donor.usp_Commitment_Manage ActionId 5).
        /// Response Details: Success "Data Retrieved Successfully." with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetMineAsync(CommitmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () => await repository.GetMineAsync(query));
        }

        /// <summary>
        /// Returns the events the caller can pledge to.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of the pledge page.
        /// Request Flow: CommitmentController.GetEventPicker() -> CommitmentService.GetEventPickerAsync() -> ICommitmentRepository.GetEventPickerAsync().
        /// Validation Details: None.
        /// Business Logic: The fund-raising, not-deleted events of the caller's organisations (home and accepted memberships).
        /// Repository Interaction: Calls ICommitmentRepository.GetEventPickerAsync() (Donor.usp_Commitment_Manage ActionId 2).
        /// Response Details: Success with the events; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        public Task<ResultArgs> GetEventPickerAsync()
        {
            return ReadAsync(async () => await repository.GetEventPickerAsync());
        }

        /// <summary>
        /// Returns the pledge form of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: The in-kind panel of the legacy Make Donation page (GetDetailsforDonation; deactivated items were offered, defect 21).
        /// Request Flow: CommitmentController.GetPledgeForm() -> CommitmentService.GetPledgeFormAsync() -> ICommitmentRepository.GetPledgeFormAsync().
        /// Validation Details: None.
        /// Business Logic: An event that is not a fund-raising, not-deleted event of one of the caller's organisations is NotFound.
        /// Repository Interaction: Calls ICommitmentRepository.GetPledgeFormAsync() (Donor.usp_Commitment_Manage ActionId 4).
        /// Response Details: Success with the form; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the form.</returns>
        public Task<ResultArgs> GetPledgeFormAsync(int eventId)
        {
            return ReadAsync<object?>(async () => await repository.GetPledgeFormAsync(eventId));
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the caller's pledges of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Commitment (legacy save-committment; a quantity 0 stayed an open pledge, defect 12).
        /// Request Flow: CommitmentController.SavePledges() -> CommitmentService.SavePledgesAsync() -> ICommitmentRepository.SavePledgesAsync().
        /// Validation Details: PledgeSaveDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure. Outcomes: Done Success "Saved Successfully." (legacy toast); NotFound NotFound (the
        /// event, or a group that is not one of the caller's joined groups); InvalidReference UnprocessableEntity "The Items Are Not Valid For This
        /// Event."; any other code InternalServerError "Failed To Save Record.". An exception is InternalServerError: nothing was saved.
        /// Repository Interaction: Calls ICommitmentRepository.SavePledgesAsync() (Donor.usp_Commitment_Manage ActionId 1).
        /// Response Details: ResultArgs with a CommitmentSaveResult on Success.
        /// </remarks>
        /// <param name="input">The event, the donor type, the group and the lines.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePledgesAsync(PledgeSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SavePledgesAsync(input);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.InvalidReference:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PledgeItemsInvalid;
                        break;
                    case DonationOutcome.NameInUse:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.ExistingDonor:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.AccountUnavailable:
                    case DonationOutcome.InvalidReceiver:
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveCommitmentFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the caller's own pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Commitments (legacy Delete-commitment-details: a GET, no donor check on an item pledge, a hard delete of a money
        /// pledge; defects 1, 2 and 13).
        /// Request Flow: CommitmentController.DeleteMine() -> CommitmentService.DeleteMineAsync() -> ICommitmentRepository.DeleteMineAsync().
        /// Validation Details: CommitmentDeleteDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success "Deleted Successfully."; NotFound NotFound (another donor's, unknown, received or already
        /// deleted); Paid UnprocessableEntity "A Paid Pledge Cannot Be Deleted."; any other code InternalServerError.
        /// Repository Interaction: Calls ICommitmentRepository.DeleteMineAsync() (Donor.usp_Commitment_Manage ActionId 3).
        /// Response Details: ResultArgs with the status and the message.
        /// </remarks>
        /// <param name="input">The item pledge or the money pledge.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMineAsync(CommitmentDeleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var deleted = await repository.DeleteMineAsync(input);
                switch ((DonationOutcome)deleted.Outcome)
                {
                    case DonationOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DeleteSuccess;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.Paid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PledgePaid;
                        break;
                    case DonationOutcome.NameInUse:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidReference:
                    case DonationOutcome.ExistingDonor:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.AccountUnavailable:
                    case DonationOutcome.InvalidReceiver:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.DeleteFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveCommitmentFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Runs a read and wraps it: a null answer is NotFound "No Record Found.", any other answer Success "Data Retrieved Successfully.", an
        /// exception InternalServerError (logged).
        /// </summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="read">The read.</param>
        /// <returns>ResultArgs with the answer.</returns>
        private async Task<ResultArgs> ReadAsync<T>(Func<Task<T>> read)
        {
            var result = new ResultArgs();
            try
            {
                var data = await read();
                if (data is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = data;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetCommitmentsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion Helpers
    }
}
