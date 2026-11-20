namespace CatholicConnect.Donor.Application.Contracts.EventSetting
{
    /// <summary>
    /// Service contract of Upcoming Events and Event Settings of the Admin's organisation in the Donor microservice (D-B.2, D-B.3, PHASE.md 1.1
    /// Q6, Q8). Acts as the business-logic layer between EventSettingController and IEventSettingRepository.
    /// Responsibility:
    /// - Declares the upcoming list, the settings list and the settings save, and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IEventSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the upcoming fund-raising events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Upcoming Events.
        /// Request Flow: EventSettingController.GetUpcoming() -> IEventSettingService.GetUpcomingAsync() -> IEventSettingRepository.GetUpcomingAsync().
        /// Validation Details: UpcomingEventQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IEventSettingRepository.GetUpcomingAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetUpcomingAsync(UpcomingEventQueryDTO query);

        /// <summary>
        /// Returns one page of the Event Settings switches.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Settings.
        /// Request Flow: EventSettingController.GetSettings() -> IEventSettingService.GetSettingsAsync() -> IEventSettingRepository.GetSettingsAsync().
        /// Validation Details: EventSettingQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IEventSettingRepository.GetSettingsAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetSettingsAsync(EventSettingQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the switches of events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Event Settings.
        /// Request Flow: EventSettingController.SaveSettings() -> IEventSettingService.SaveSettingsAsync() -> IEventSettingRepository.SaveSettingsAsync().
        /// Validation Details: EventSettingSaveDTOValidator ran before the action.
        /// Business Logic: Done -> Success "Updated Successfully."; NotFound -> NotFound.
        /// Repository Interaction: Calls IEventSettingRepository.SaveSettingsAsync().
        /// Response Details: ResultArgs with the outcome row.
        /// </remarks>
        /// <param name="input">The switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSettingsAsync(EventSettingSaveDTO input);

        #endregion PUT Methods
    }
}
