namespace CatholicConnect.Event.Application.Contracts.Speaker
{
    /// <summary>
    /// Service interface for the speakers of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Speakers page (list, existing users, view, add, edit, delete, logo); every method answers a ResultArgs with an explicit
    ///   status code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface ISpeakerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the speakers of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Speakers page.
        /// Request Flow: SpeakerController.GetSpeakers() -> ISpeakerService.GetSpeakerListAsync() -> ISpeakerRepository.GetSpeakerListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls ISpeakerRepository.GetSpeakerListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSpeakerListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: SpeakerController.GetSpeakerById() -> ISpeakerService.GetSpeakerByIdAsync() -> ISpeakerRepository.GetSpeakerByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A speaker of another event or parish, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls ISpeakerRepository.GetSpeakerByIdAsync().
        /// Response Details: Success with the speaker; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs containing the speaker.</returns>
        Task<ResultArgs> GetSpeakerByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns one page of the active users of the parish that can be chosen as speakers.
        /// </summary>
        /// <remarks>
        /// Purpose: The existing-users picker of the speaker form.
        /// Request Flow: SpeakerController.GetExistingUsers() -> ISpeakerService.GetExistingUserListAsync() -> ISpeakerRepository.GetExistingUserListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Every row says whether the user is already a speaker of the event.
        /// Repository Interaction: Calls ISpeakerRepository.GetExistingUserListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetExistingUserListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns the logo of a speaker as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on a speaker card and the edit form (the app loads it as a blob).
        /// Request Flow: SpeakerController.GetSpeakerLogo() -> ISpeakerService.GetSpeakerLogoAsync() -> ISpeakerRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: No logo, another event or parish, or a missing file answers NotFound.
        /// Repository Interaction: Calls ISpeakerRepository.GetSpeakerLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetSpeakerLogoAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a speaker to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SpeakerController.SaveSpeaker() -> ISpeakerService.AddSpeakerAsync() -> ISpeakerRepository.AddSpeakerAsync().
        /// Validation Details: SpeakerDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, NotFound, Conflict (duplicate, Completed, module off) or UnprocessableEntity (user not valid).
        /// Repository Interaction: Calls ISpeakerRepository.AddSpeakerAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSpeakerAsync(int eventId, SpeakerDTO input);

        /// <summary>
        /// Uploads the logo of a speaker, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo field of the speaker form.
        /// Request Flow: SpeakerController.UploadSpeakerLogo() -> ISpeakerService.UploadSpeakerLogoAsync() -> ISpeakerRepository and IFileHandlerService.
        /// Validation Details: EventLogoDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The row is written first and the file second under a server-chosen name; a failed save restores the previous logo; the previous file is removed.
        /// Repository Interaction: Calls ISpeakerRepository.SetSpeakerLogoAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadSpeakerLogoAsync(int eventId, int id, EventLogoDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SpeakerController.UpdateSpeaker() -> ISpeakerService.UpdateSpeakerAsync() -> ISpeakerRepository.UpdateSpeakerAsync().
        /// Validation Details: SpeakerDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound, Conflict or UnprocessableEntity.
        /// Repository Interaction: Calls ISpeakerRepository.UpdateSpeakerAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSpeakerAsync(int eventId, int id, SpeakerDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a speaker of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a speaker card.
        /// Request Flow: SpeakerController.DeleteSpeaker() -> ISpeakerService.DeleteSpeakerAsync() -> ISpeakerRepository.DeleteSpeakerAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls ISpeakerRepository.DeleteSpeakerAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSpeakerAsync(int eventId, int id);

        /// <summary>
        /// Removes the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the logo field.
        /// Request Flow: SpeakerController.DeleteSpeakerLogo() -> ISpeakerService.DeleteSpeakerLogoAsync() -> ISpeakerRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the file removed second; a failed file delete is logged, not shown.
        /// Repository Interaction: Calls ISpeakerRepository.SetSpeakerLogoAsync() with no file name.
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSpeakerLogoAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
