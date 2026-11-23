namespace CatholicConnect.Donor.Application.Services.EventSetting
{
    /// <summary>
    /// Business-logic implementation of IEventSettingService for the Donor microservice.
    /// Service Responsibility:
    /// - Reads the upcoming events and the Event Settings switches of the Admin's organisation (the token's; the repository passes it), saves the
    ///   switches all or nothing on the legacy table Donor.EventFundRaisingStatus, and owns every ResultArgs.
    /// </summary>
    public class EventSettingService(IEventSettingRepository repository, UserContextData userContext, ILogger<EventSettingService> logger): IEventSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the upcoming fund-raising events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Upcoming Events (legacy get-upcoming-event-details: the organisation from the browser, deleted events listed, another status
        /// rule than the dashboard, a TypeError in the page, defect 17).
        /// Request Flow: EventSettingController.GetUpcoming() -> EventSettingService.GetUpcomingAsync() -> IEventSettingRepository.GetUpcomingAsync().
        /// Validation Details: UpcomingEventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IEventSettingRepository.GetUpcomingAsync() (Donor.usp_EventDonor_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetUpcomingAsync(UpcomingEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetUpcomingAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetUpcomingEventsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Event Settings switches.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Settings (legacy GetAllevents: the organisation from the browser, client paging, defects 9 and 26).
        /// Request Flow: EventSettingController.GetSettings() -> EventSettingService.GetSettingsAsync() -> IEventSettingRepository.GetSettingsAsync().
        /// Validation Details: EventSettingQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; a missing settings row reads as Show and Default.
        /// Repository Interaction: Calls IEventSettingRepository.GetSettingsAsync() (Donor.usp_EventDonor_Manage ActionId 5).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetSettingsAsync(EventSettingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetSettingsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventSettingsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the switches of events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Event Settings (legacy SaveEventFundstatus: a GET with positional comma lists, no organisation check, no
        /// transaction, an insert that kept the default survey whatever was chosen, "Updated Failed.", defects 10, 18 and 25).
        /// Request Flow: EventSettingController.SaveSettings() -> EventSettingService.SaveSettingsAsync() -> IEventSettingRepository.SaveSettingsAsync().
        /// Validation Details: EventSettingSaveDTOValidator ran before the action (1 to 100 rows, an event once).
        /// Business Logic: Outcome Done -> Success "Updated Successfully." (legacy toast); NotFound (an event that is not a fund-raising,
        /// not-deleted event of the organisation; nothing saved) -> NotFound "No Record Found."; any other code -> InternalServerError "Failed To
        /// Save Record.".
        /// Repository Interaction: Calls IEventSettingRepository.SaveSettingsAsync() (Donor.usp_EventDonor_Manage ActionId 6).
        /// Response Details: ResultArgs with the EventSettingSaveResult on Done, else no data.
        /// </remarks>
        /// <param name="input">The switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSettingsAsync(EventSettingSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveSettingsAsync(input);
                var outcome = (DonationOutcome)saved.Outcome;
                if (outcome == DonationOutcome.Done)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
                else if (outcome == DonationOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveEventSettingsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
