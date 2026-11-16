namespace CatholicConnect.Donor.Application.Services.Pledge
{
    /// <summary>
    /// Business-logic implementation of IPledgeService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IPledgeRepository, maps the outcome codes of Donor.usp_Commitment_Manage (DonationOutcome) to a status and a catalog message, and
    ///   owns every ResultArgs. Every read and write is bounded by the token's organisation; another organisation's event, donor or pledge is
    ///   NotFound (legacy defect 1). A failed confirmation is never reported as saved.
    /// </summary>
    public class PledgeService(IPledgeRepository repository, UserContextData userContext, ILogger<PledgeService> logger): IPledgeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open item pledges and unpaid money pledges of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab (legacy get-committment).
        /// Request Flow: PledgeController.GetList() -> PledgeService.GetListAsync() -> IPledgeRepository.GetListAsync().
        /// Validation Details: PledgeQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success.
        /// Repository Interaction: Calls IPledgeRepository.GetListAsync() (Donor.usp_Commitment_Manage ActionId 6).
        /// Response Details: Success "Data Retrieved Successfully." with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, sort and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetListAsync(PledgeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () => await repository.GetListAsync(query));
        }

        /// <summary>
        /// Returns one page of the pledge status per item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledge Status tab (legacy get-committment-status).
        /// Request Flow: PledgeController.GetStatus() -> PledgeService.GetStatusAsync() -> IPledgeRepository.GetStatusAsync().
        /// Validation Details: PledgeStatusQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success; the sums are computed in SQL and never below 0.
        /// Repository Interaction: Calls IPledgeRepository.GetStatusAsync() (Donor.usp_Commitment_Manage ActionId 7).
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging and the event filter.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetStatusAsync(PledgeStatusQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () => await repository.GetStatusAsync(query));
        }

        /// <summary>
        /// Returns the Confirm Donation page of one donor and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm Donation page (legacy get-inkind-committment).
        /// Request Flow: PledgeController.GetConfirmation() -> PledgeService.GetConfirmationAsync() -> IPledgeRepository.GetConfirmationAsync().
        /// Validation Details: PledgeConfirmationQueryDTOValidator ran before the action.
        /// Business Logic: A donor without an open pledge of that type on an event of the organisation is NotFound.
        /// Repository Interaction: Calls IPledgeRepository.GetConfirmationAsync() (Donor.usp_Commitment_Manage ActionId 8).
        /// Response Details: Success with the page; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The donor, the event and the donor type.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetConfirmationAsync(PledgeConfirmationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync<object?>(async () => await repository.GetConfirmationAsync(query));
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the received quantities of open pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm (legacy confirm-Inkindcommittment-admin; no transaction, a partial receipt closed the pledge, defect 10).
        /// Request Flow: PledgeController.Confirm() -> PledgeService.ConfirmAsync() -> IPledgeRepository.ConfirmAsync().
        /// Validation Details: PledgeConfirmDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure. Outcomes: Done Success "Saved Successfully." (legacy toast); NotFound NotFound (a
        /// pledge that is not an open pledge of that event of the organisation); InvalidReceiver UnprocessableEntity "Received By Must Be An Admin
        /// Of The Organization."; InvalidReference UnprocessableEntity "The Items Are Not Valid For This Event."; any other code
        /// InternalServerError. An exception is InternalServerError: nothing was saved.
        /// Repository Interaction: Calls IPledgeRepository.ConfirmAsync() (Donor.usp_Commitment_Manage ActionId 9).
        /// Response Details: ResultArgs with a PledgeConfirmSaveResult on Success.
        /// </remarks>
        /// <param name="input">The event and the received rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ConfirmAsync(PledgeConfirmDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.ConfirmAsync(input);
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
                    case DonationOutcome.InvalidReceiver:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.ReceiverNotAdmin;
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
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ConfirmPledgeFailed, input.EventId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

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
                AppLogger.LogError(logger, ex, DonorLogMessages.GetPledgesFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion Helpers
    }
}
