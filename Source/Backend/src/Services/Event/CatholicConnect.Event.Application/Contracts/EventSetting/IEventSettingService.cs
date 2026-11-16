namespace CatholicConnect.Event.Application.Contracts.EventSetting
{
    /// <summary>
    /// Service contract for the event settings (module switches) of the Event microservice.
    /// Acts as the business-logic layer between EventSettingController and IEventSettingRepository.
    /// Responsibility:
    /// - Declares the get and update operations of the nine switches of one event.
    /// </summary>
    public interface IEventSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Event Settings page.
        /// Request Flow: EventSettingController.GetEventSetting() -> IEventSettingService.GetEventSettingAsync() -> IEventSettingRepository.GetEventSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IEventSettingRepository.GetEventSettingAsync().
        /// Response Details: Success with the settings; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetEventSettingAsync(int eventId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the module switches of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Event Settings page.
        /// Request Flow: EventSettingController.UpdateEventSetting() -> IEventSettingService.UpdateEventSettingAsync() -> IEventSettingRepository.UpdateEventSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome; the Discounts switch of a Completed event cannot change.
        /// Repository Interaction: Calls IEventSettingRepository.UpdateEventSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The nine switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateEventSettingAsync(int eventId, EventSettingDTO input);

        #endregion PUT Methods
    }
}
