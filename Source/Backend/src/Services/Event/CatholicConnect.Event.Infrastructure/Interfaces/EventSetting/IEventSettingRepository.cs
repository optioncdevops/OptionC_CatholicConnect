namespace CatholicConnect.Event.Infrastructure.Interfaces.EventSetting
{
    /// <summary>
    /// Repository interface for the event settings (module switches) of the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_EventSetting_Manage used by EventSettingService.
    /// </summary>
    public interface IEventSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the settings of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Event Settings page.
        /// Request Flow: IEventSettingService.GetEventSettingAsync() -> IEventSettingRepository.GetEventSettingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (get) of Event.usp_EventSetting_Manage.
        /// Response Details: The settings, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The settings or null.</returns>
        Task<EventSettingResult?> GetEventSettingAsync(int eventId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the module switches of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Event Settings page.
        /// Request Flow: IEventSettingService.UpdateEventSettingAsync() -> IEventSettingRepository.UpdateEventSettingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a change of the Discounts switch on a Completed event.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (update) of Event.usp_EventSetting_Manage.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The nine switches.</param>
        /// <returns>The outcome of the update.</returns>
        Task<EventSaveResult> UpdateEventSettingAsync(int eventId, EventSettingDTO input);

        #endregion PUT Methods
    }
}
