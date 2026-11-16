namespace CatholicConnect.Donor.Application.Services.Donation
{
    /// <summary>
    /// Business-logic implementation of IDonationService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IDonationRepository, maps the outcome codes of Donor.usp_Donation_Manage (DonationOutcome) to a status and a catalog message (the
    ///   legacy texts "Approved Successfully." / "Rejected Successfully."), and owns every ResultArgs. Every read is bounded by the token's
    ///   organisation; a donor or group of another organisation is NotFound.
    /// </summary>
    public class DonationService(IDonationRepository repository, UserContextData userContext, ILogger<DonationService> logger): IDonationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the paid online donations summed per donor (or group and member) and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Online Cash tab (legacy GetDonationDetails FilterId 1).
        /// Request Flow: DonationController.GetOnline() -> DonationService.GetOnlineAsync() -> IDonationRepository.GetOnlineAsync().
        /// Validation Details: DonationQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success.
        /// Repository Interaction: Calls IDonationRepository.GetOnlineAsync() (Donor.usp_Donation_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetOnlineAsync(DonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () => await repository.GetOnlineAsync(query));
        }

        /// <summary>
        /// Returns the paid online donations of one row of the online list and their Grand Total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donation History dialog (legacy get-online-donation-history; the Grand Total was summed in the browser).
        /// Request Flow: DonationController.GetOnlineHistory() -> DonationService.GetOnlineHistoryAsync() -> IDonationRepository.GetOnlineHistoryAsync().
        /// Validation Details: DonationHistoryQueryDTOValidator ran before the action.
        /// Business Logic: The Grand Total is the decimal sum of the amounts.
        /// Repository Interaction: Calls IDonationRepository.GetOnlineHistoryAsync() (Donor.usp_Donation_Manage ActionId 3).
        /// Response Details: Success with an OnlineHistoryResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The row and the date filter.</param>
        /// <returns>ResultArgs with the donations.</returns>
        public Task<ResultArgs> GetOnlineHistoryAsync(DonationHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () =>
            {
                var items = await repository.GetOnlineHistoryAsync(query);
                return new OnlineHistoryResult { Items = items, TotalAmount = items.Sum(item => item.Amount) };
            });
        }

        /// <summary>
        /// Returns one page of the in-hand cash donations, gift lines and approved cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Hand Cash / Gifts tab (legacy GetDonationDetails FilterId 2).
        /// Request Flow: DonationController.GetInHand() -> DonationService.GetInHandAsync() -> IDonationRepository.GetInHandAsync().
        /// Validation Details: DonationQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success.
        /// Repository Interaction: Calls IDonationRepository.GetInHandAsync() (Donor.usp_Donation_Manage ActionId 4).
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetInHandAsync(DonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () => await repository.GetInHandAsync(query));
        }

        /// <summary>
        /// Returns one page of the cheques of any status.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checks Cleared tab (legacy GetDonationDetails FilterId 3).
        /// Request Flow: DonationController.GetCheques() -> DonationService.GetChequesAsync() -> IDonationRepository.GetChequesAsync().
        /// Validation Details: DonationQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success.
        /// Repository Interaction: Calls IDonationRepository.GetChequesAsync() (Donor.usp_Donation_Manage ActionId 5).
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetChequesAsync(DonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync(async () => await repository.GetChequesAsync(query));
        }

        /// <summary>
        /// Returns the donor block and one page of the donations of a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The single donor donations view (legacy get-individual-donor-donation-details: no membership check, New York default).
        /// Request Flow: DonationController.GetDonorDonations() -> DonationService.GetDonorDonationsAsync() -> IDonationRepository.GetDonorDonationsAsync().
        /// Validation Details: DonorDonationQueryDTOValidator ran before the action.
        /// Business Logic: A donor who is not a member of the organisation (membership or account deleted, another organisation, unknown) is
        /// NotFound.
        /// Repository Interaction: Calls IDonationRepository.GetDonorDonationsAsync() (Donor.usp_Donation_Manage ActionId 6).
        /// Response Details: Success with a DonorDonationsResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The donor and paging.</param>
        /// <returns>ResultArgs with the view.</returns>
        public Task<ResultArgs> GetDonorDonationsAsync(DonorDonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync<object?>(async () => await repository.GetDonorDonationsAsync(query));
        }

        /// <summary>
        /// Returns one page of the donations made for a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group donations dialog (legacy get-group-donations, no organisation check).
        /// Request Flow: DonationController.GetGroupDonations() -> DonationService.GetGroupDonationsAsync() -> IDonationRepository.GetGroupDonationsAsync().
        /// Validation Details: GroupDonationQueryDTOValidator ran before the action.
        /// Business Logic: A group that is not one of the organisation's is NotFound; only the donations to the organisation are listed.
        /// Repository Interaction: Calls IDonationRepository.GetGroupDonationsAsync() (Donor.usp_Donation_Manage ActionId 7).
        /// Response Details: Success with the page; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The group and paging.</param>
        /// <returns>ResultArgs with the page.</returns>
        public Task<ResultArgs> GetGroupDonationsAsync(GroupDonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return ReadAsync<object?>(async () => await repository.GetGroupDonationsAsync(query));
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a Submitted cheque of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve / reject of the Checks Cleared tab (legacy update-check-payment, a GET with no status rule; defects 2 and 6).
        /// Request Flow: DonationController.SetChequeStatus() -> DonationService.SetChequeStatusAsync() -> IDonationRepository.SetChequeStatusAsync().
        /// Validation Details: ChequeStatusDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure. Outcomes: Done Success "Approved Successfully." / "Rejected Successfully."; NotFound
        /// NotFound (another organisation's, unknown or not a cheque); InvalidState UnprocessableEntity (not Submitted); any other code
        /// InternalServerError.
        /// Repository Interaction: Calls IDonationRepository.SetChequeStatusAsync() (Donor.usp_Donation_Manage ActionId 1).
        /// Response Details: ResultArgs with the status and the message.
        /// </remarks>
        /// <param name="input">The cheque, the decision and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetChequeStatusAsync(ChequeStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SetChequeStatusAsync(input);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = input.Approve ? DonorMessages.ChequeApproved : DonorMessages.ChequeRejected;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.InvalidState:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.ChequeNotSubmitted;
                        break;
                    case DonationOutcome.NameInUse:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidReference:
                    case DonationOutcome.ExistingDonor:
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
                AppLogger.LogError(logger, ex, DonorLogMessages.ChequeStatusFailed, input.ChequeId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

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
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonationsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion Helpers
    }
}
