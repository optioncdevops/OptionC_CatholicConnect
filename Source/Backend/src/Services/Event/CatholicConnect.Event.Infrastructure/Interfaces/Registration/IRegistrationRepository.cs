namespace CatholicConnect.Event.Infrastructure.Interfaces.Registration
{
    /// <summary>
    /// Repository interface for the registration settings and the registration form of an event in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_RegistrationSetting_Manage and Event.usp_RegistrationForm_Manage used by RegistrationService; the parish and
    ///   the user come from UserContextData, never from the request.
    /// </summary>
    public interface IRegistrationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the registration settings of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Settings page.
        /// Request Flow: IRegistrationService.GetRegistrationSettingAsync() -> IRegistrationRepository.GetRegistrationSettingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no row; an event without saved settings answers the defaults (registration off).
        /// Repository Interaction: Runs ActionId DefaultNumber.One (get) of Event.usp_RegistrationSetting_Manage.
        /// Response Details: The settings, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The settings, or null when the event is not of the parish.</returns>
        Task<RegistrationSettingResult?> GetRegistrationSettingAsync(int eventId);

        /// <summary>
        /// Reads the registration form of an event with the event header and its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Form page.
        /// Request Flow: IRegistrationService.GetRegistrationFormAsync() -> IRegistrationRepository.GetRegistrationFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (get) of Event.usp_RegistrationForm_Manage (two result sets).
        /// Response Details: The form, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form, or null when the event is not of the parish.</returns>
        Task<RegistrationFormResult?> GetRegistrationFormAsync(int eventId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the registration settings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Settings page.
        /// Request Flow: IRegistrationService.SaveRegistrationSettingAsync() -> IRegistrationRepository.SaveRegistrationSettingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date texts were validated before the action ran.
        /// Business Logic: The procedure checks the event and the Completed lock, clears the period when registration is off, and checks the end against the event.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (save) of Event.usp_RegistrationSetting_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome of the save.</returns>
        Task<TicketingSaveResult> SaveRegistrationSettingAsync(int eventId, RegistrationSettingDTO input);

        /// <summary>
        /// Saves the registration form of an event whole.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Form page.
        /// Request Flow: IRegistrationService.SaveRegistrationFormAsync() -> IRegistrationRepository.SaveRegistrationFormAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The questions are passed as a JSON array in the order of the form; the procedure updates, adds and removes them in one transaction.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (save) of Event.usp_RegistrationForm_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the save.</returns>
        Task<TicketingSaveResult> SaveRegistrationFormAsync(int eventId, RegistrationFormDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question of the registration form of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a question.
        /// Request Flow: IRegistrationService.DeleteRegistrationQuestionAsync() -> IRegistrationRepository.DeleteRegistrationQuestionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and deletes the question.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (delete a question) of Event.usp_RegistrationForm_Manage.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<TicketingSaveResult> DeleteRegistrationQuestionAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
