namespace CatholicConnect.Event.Application.Contracts.Registration
{
    /// <summary>
    /// Service interface for the registration settings and the registration form (custom questions) of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Registration Settings and Registration Form pages; every method answers a ResultArgs with an explicit status code
    ///   and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IRegistrationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the registration settings of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Settings page.
        /// Request Flow: RegistrationController.GetRegistrationSettings() -> IRegistrationService.GetRegistrationSettingAsync() -> IRegistrationRepository.GetRegistrationSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IRegistrationRepository.GetRegistrationSettingAsync().
        /// Response Details: Success with the settings; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetRegistrationSettingAsync(int eventId);

        /// <summary>
        /// Returns the registration form of an event with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Form page.
        /// Request Flow: RegistrationController.GetRegistrationForm() -> IRegistrationService.GetRegistrationFormAsync() -> IRegistrationRepository.GetRegistrationFormAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IRegistrationRepository.GetRegistrationFormAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetRegistrationFormAsync(int eventId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the registration settings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Settings page.
        /// Request Flow: RegistrationController.SaveRegistrationSettings() -> IRegistrationService.SaveRegistrationSettingAsync() -> IRegistrationRepository.SaveRegistrationSettingAsync().
        /// Validation Details: RegistrationSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IRegistrationRepository.SaveRegistrationSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveRegistrationSettingAsync(int eventId, RegistrationSettingDTO input);

        /// <summary>
        /// Saves the registration form of an event whole.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Form page.
        /// Request Flow: RegistrationController.SaveRegistrationForm() -> IRegistrationService.SaveRegistrationFormAsync() -> IRegistrationRepository.SaveRegistrationFormAsync().
        /// Validation Details: RegistrationFormDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IRegistrationRepository.SaveRegistrationFormAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveRegistrationFormAsync(int eventId, RegistrationFormDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question of the registration form of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a question.
        /// Request Flow: RegistrationController.DeleteRegistrationQuestion() -> IRegistrationService.DeleteRegistrationQuestionAsync() -> IRegistrationRepository.DeleteRegistrationQuestionAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status and a catalog message.
        /// Repository Interaction: Calls IRegistrationRepository.DeleteRegistrationQuestionAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteRegistrationQuestionAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
