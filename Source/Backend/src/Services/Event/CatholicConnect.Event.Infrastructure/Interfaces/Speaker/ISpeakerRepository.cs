namespace CatholicConnect.Event.Infrastructure.Interfaces.Speaker
{
    /// <summary>
    /// Repository interface for the speakers of an event in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Speaker_Manage used by SpeakerService; the parish and the user come from UserContextData, never from the request.
    /// </summary>
    public interface ISpeakerRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the speakers of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Speakers page.
        /// Request Flow: ISpeakerService.GetSpeakerListAsync() -> ISpeakerRepository.GetSpeakerListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (list) of Event.usp_Speaker_Manage (three result sets).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<EventContentPage<SpeakerResult>?> GetSpeakerListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads one speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISpeakerService.GetSpeakerByIdAsync() -> ISpeakerRepository.GetSpeakerByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A speaker of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (get by id) of Event.usp_Speaker_Manage.
        /// Response Details: The speaker, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The speaker, or null.</returns>
        Task<SpeakerResult?> GetSpeakerByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads one page of the active users of the parish that can be chosen as speakers.
        /// </summary>
        /// <remarks>
        /// Purpose: The existing-users picker of the speaker form.
        /// Request Flow: ISpeakerService.GetExistingUserListAsync() -> ISpeakerRepository.GetExistingUserListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Every row says whether the user is already a speaker of the event.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (existing users) of Event.usp_Speaker_Manage (two result sets).
        /// Response Details: A PagedResult of SpeakerUserResult.
        /// </remarks>
        /// <param name="query">The event, paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SpeakerUserResult>> GetExistingUserListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads the file name of the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo through GetSpeakerLogo.
        /// Request Flow: ISpeakerService.GetSpeakerLogoAsync() -> ISpeakerRepository.GetSpeakerLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A logo of another event or parish, or none, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Eight (get logo file name) of Event.usp_Speaker_Manage.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> GetSpeakerLogoFileNameAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a speaker to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISpeakerService.AddSpeakerAsync() -> ISpeakerRepository.AddSpeakerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch, the user and the duplicate e-mail or user.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (insert) of Event.usp_Speaker_Manage.
        /// Response Details: The outcome row: the new identifier, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<ContentSaveResult> AddSpeakerAsync(int eventId, SpeakerDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISpeakerService.UpdateSpeakerAsync() -> ISpeakerRepository.UpdateSpeakerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch, the speaker, the user and the duplicate e-mail or user.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (update) of Event.usp_Speaker_Manage.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>The outcome of the update.</returns>
        Task<ContentSaveResult> UpdateSpeakerAsync(int eventId, int id, SpeakerDTO input);

        /// <summary>
        /// Sets or removes the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded logo before its file is saved, restore the previous one when the save failed, or remove the logo.
        /// Request Flow: ISpeakerService.UploadSpeakerLogoAsync() / DeleteSpeakerLogoAsync() -> ISpeakerRepository.SetSpeakerLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch and the speaker, and returns the previous file name.
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (set logo) of Event.usp_Speaker_Manage.
        /// Response Details: The outcome row: 1 with the previous file name, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to remove the logo.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetSpeakerLogoAsync(int eventId, int id, string? fileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a speaker of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a speaker card.
        /// Request Flow: ISpeakerService.DeleteSpeakerAsync() -> ISpeakerRepository.DeleteSpeakerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the row deleted.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (delete) of Event.usp_Speaker_Manage.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<ContentSaveResult> DeleteSpeakerAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
