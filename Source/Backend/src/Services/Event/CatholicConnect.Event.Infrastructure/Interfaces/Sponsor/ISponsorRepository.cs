namespace CatholicConnect.Event.Infrastructure.Interfaces.Sponsor
{
    /// <summary>
    /// Repository interface for the sponsors of an event in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Sponsor_Manage used by SponsorService; the parish and the user come from UserContextData, never from the request.
    /// </summary>
    public interface ISponsorRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the sponsors of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sponsors page.
        /// Request Flow: ISponsorService.GetSponsorListAsync() -> ISponsorRepository.GetSponsorListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (list) of Event.usp_Sponsor_Manage (three result sets).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<EventContentPage<SponsorResult>?> GetSponsorListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads one sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISponsorService.GetSponsorByIdAsync() -> ISponsorRepository.GetSponsorByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A sponsor of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (get by id) of Event.usp_Sponsor_Manage.
        /// Response Details: The sponsor, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The sponsor, or null.</returns>
        Task<SponsorResult?> GetSponsorByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads the file name of the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo through GetSponsorLogo.
        /// Request Flow: ISponsorService.GetSponsorLogoAsync() -> ISponsorRepository.GetSponsorLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A logo of another event or parish, or none, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (get logo file name) of Event.usp_Sponsor_Manage.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> GetSponsorLogoFileNameAsync(int eventId, int id);

        /// <summary>
        /// Reads the Sponsorship Type list of the organisation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The type dropdown of the sponsor form.
        /// Request Flow: ISponsorService.GetSponsorshipTypesAsync() -> ISponsorRepository.GetSponsorshipTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure seeds Title Sponsor and Associate Sponsor on the first read and answers nothing for an event that is not of the parish.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryAsync.
        /// Response Details: The rows (Id, Name), by name.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The sponsorship types.</returns>
        Task<List<EventLookupResult>> GetSponsorshipTypesAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a sponsor to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISponsorService.AddSponsorAsync() -> ISponsorRepository.AddSponsorAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and keeps only the fields of the donation type.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (insert) of Event.usp_Sponsor_Manage.
        /// Response Details: The outcome row: the new identifier, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<ContentSaveResult> AddSponsorAsync(int eventId, SponsorDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISponsorService.UpdateSponsorAsync() -> ISponsorRepository.UpdateSponsorAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch and the sponsor.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (update) of Event.usp_Sponsor_Manage.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>The outcome of the update.</returns>
        Task<ContentSaveResult> UpdateSponsorAsync(int eventId, int id, SponsorDTO input);

        /// <summary>
        /// Sets or removes the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded logo before its file is saved, restore the previous one when the save failed, or remove the logo.
        /// Request Flow: ISponsorService.UploadSponsorLogoAsync() / DeleteSponsorLogoAsync() -> ISponsorRepository.SetSponsorLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch and the sponsor, and returns the previous file name.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (set logo) of Event.usp_Sponsor_Manage.
        /// Response Details: The outcome row: 1 with the previous file name, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to remove the logo.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetSponsorLogoAsync(int eventId, int id, string? fileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a sponsor of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a sponsor card.
        /// Request Flow: ISponsorService.DeleteSponsorAsync() -> ISponsorRepository.DeleteSponsorAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the row deleted.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (delete) of Event.usp_Sponsor_Manage.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<ContentSaveResult> DeleteSponsorAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
