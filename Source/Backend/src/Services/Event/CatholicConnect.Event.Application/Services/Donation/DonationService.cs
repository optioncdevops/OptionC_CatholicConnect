namespace CatholicConnect.Event.Application.Services.Donation
{
    /// <summary>
    /// Business-logic implementation of IDonationService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Donations page, maps the typed procedure outcomes (DonationSaveStatus) to catalog messages and explicit status codes and
    ///   logs failures; the parish and the user are the signed-in user's (in the repository), never a value of the request. The donations are the Event service's own
    ///   records (decision P8-1): nothing of the Donor service is read or written.
    /// </summary>
    public class DonationService(IDonationRepository repository, UserContextData userContext, ILogger<DonationService> logger): IDonationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donations of an event with the header and the total amount.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Donations page.
        /// Request Flow: DonationController.GetDonations() -> DonationService.GetDonationListAsync() -> IDonationRepository.GetDonationListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDonationRepository.GetDonationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the DonationPage; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDonationListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var page = await repository.GetDonationListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetDonationsFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pledges visitors made to an event with the header and the pledged total.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pledges tab of the Donations page.
        /// Request Flow: DonationController.GetPledges() -> DonationService.GetPledgeListAsync() -> IDonationRepository.GetPledgeListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDonationRepository.GetPledgeListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the PledgePage; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPledgeListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var page = await repository.GetPledgeListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetPledgesFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one donation with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: DonationController.GetDonationById() -> DonationService.GetDonationByIdAsync() -> IDonationRepository.GetDonationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header), or an id above 0 whose donation is not of the event, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDonationRepository.GetDonationByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the DonationFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetDonationByIdAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var form = await repository.GetDonationByIdAsync(eventId, id);
                    bool found = form is not null && (id <= 0 || form.Donation is not null);
                    result.StatusCode = found ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound;
                    result.ResultData = found ? form : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetDonationByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donation to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DonationController.SaveDonation() -> DonationService.AddDonationAsync() -> IDonationRepository.AddDonationAsync().
        /// Validation Details: DonationDTOValidator ran before the action (name, amount, payment type, date format); the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// Completed event or a switched-off Donation module, UnprocessableEntity for a payment type that is not of the parish or a date in the future.
        /// Repository Interaction: Calls IDonationRepository.AddDonationAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddDonationAsync(int eventId, DonationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddDonationAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.DonationPaymentTypeInvalid),
                        DonationSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.DonationDateInvalid),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DonationsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.InUse or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive or DonationSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveDonationFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DonationController.UpdateDonation() -> DonationService.UpdateDonationAsync() -> IDonationRepository.UpdateDonationAsync().
        /// Validation Details: DonationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for an event or donation that is not of the parish, Conflict for a
        /// Completed event or a switched-off Donation module, UnprocessableEntity for a payment type that is not of the parish or a date in the future.
        /// Repository Interaction: Calls IDonationRepository.UpdateDonationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateDonationAsync(int eventId, int id, DonationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.UpdateDonationAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)saved.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.DonationPaymentTypeInvalid),
                        DonationSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.DonationDateInvalid),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DonationsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.InUse or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateDonationFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a donation.
        /// Request Flow: DonationController.DeleteDonation() -> DonationService.DeleteDonationAsync() -> IDonationRepository.DeleteDonationAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event or a switched-off Donation module.
        /// Repository Interaction: Calls IDonationRepository.DeleteDonationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteDonationAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteDonationAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (DonationSaveStatus)deleted.Result switch
                    {
                        DonationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DonationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DonationSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        DonationSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DonationsDisabled),
                        DonationSaveStatus.Exists or DonationSaveStatus.LookupInvalid or DonationSaveStatus.InUse or DonationSaveStatus.DateInvalid or DonationSaveStatus.Limit or DonationSaveStatus.ItemInactive => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteDonationFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a pledge a visitor made.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of the Pledges tab.
        /// Request Flow: DonationController.DeletePledge() -> DonationService.DeletePledgeAsync() -> IDonationRepository.DeletePledgeAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (DonationSaveStatus) to a status code and catalog message; the parish is the signed-in user's, so another parish's pledge answers NotFound.
        /// Repository Interaction: Calls IDonationRepository.DeletePledgeAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (Completed or module off); InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The pledge identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePledgeAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeletePledgeAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (PledgeSaveStatus)deleted.Result switch
                    {
                        PledgeSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        PledgeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        PledgeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        PledgeSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DonationsDisabled),
                        PledgeSaveStatus.NotFundRaising or PledgeSaveStatus.TooSoon or PledgeSaveStatus.TooMany => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeletePledgeFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
