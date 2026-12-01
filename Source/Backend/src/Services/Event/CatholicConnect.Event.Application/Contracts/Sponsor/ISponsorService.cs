namespace CatholicConnect.Event.Application.Contracts.Sponsor
{
    /// <summary>
    /// Service interface for the sponsors of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Sponsors page (list, view, add, edit, delete, logo); every method answers a ResultArgs with an explicit
    ///   status code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface ISponsorService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sponsors of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sponsors page.
        /// Request Flow: SponsorController.GetSponsors() -> ISponsorService.GetSponsorListAsync() -> ISponsorRepository.GetSponsorListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSponsorListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: SponsorController.GetSponsorById() -> ISponsorService.GetSponsorByIdAsync() -> ISponsorRepository.GetSponsorByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A sponsor of another event or parish, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorByIdAsync().
        /// Response Details: Success with the sponsor; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs containing the sponsor.</returns>
        Task<ResultArgs> GetSponsorByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the logo of a sponsor as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on a sponsor card and the edit form (the app loads it as a blob).
        /// Request Flow: SponsorController.GetSponsorLogo() -> ISponsorService.GetSponsorLogoAsync() -> ISponsorRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: No logo, another event or parish, or a missing file answers NotFound.
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetSponsorLogoAsync(int eventId, int id);

        /// <summary>
        /// Returns the Sponsorship Type list of the organisation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The type dropdown of the sponsor form.
        /// Request Flow: SponsorController.GetSponsorshipTypes() -> ISponsorService.GetSponsorshipTypesAsync() -> ISponsorRepository.GetSponsorshipTypesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the list is read for the event of the parish.
        /// Repository Interaction: Calls ISponsorRepository.GetSponsorshipTypesAsync().
        /// Response Details: Success with the list; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the sponsorship types.</returns>
        Task<ResultArgs> GetSponsorshipTypesAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a sponsor to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SponsorController.SaveSponsor() -> ISponsorService.AddSponsorAsync() -> ISponsorRepository.AddSponsorAsync().
        /// Validation Details: SponsorDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, NotFound or Conflict (Completed, module off).
        /// Repository Interaction: Calls ISponsorRepository.AddSponsorAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSponsorAsync(int eventId, SponsorDTO input);

        /// <summary>
        /// Uploads the logo of a sponsor, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo field of the sponsor form.
        /// Request Flow: SponsorController.UploadSponsorLogo() -> ISponsorService.UploadSponsorLogoAsync() -> ISponsorRepository and IFileHandlerService.
        /// Validation Details: EventLogoDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The row is written first and the file second under a server-chosen name; a failed save restores the previous logo; the previous file is removed.
        /// Repository Interaction: Calls ISponsorRepository.SetSponsorLogoAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadSponsorLogoAsync(int eventId, int id, EventLogoDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SponsorController.UpdateSponsor() -> ISponsorService.UpdateSponsorAsync() -> ISponsorRepository.UpdateSponsorAsync().
        /// Validation Details: SponsorDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls ISponsorRepository.UpdateSponsorAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSponsorAsync(int eventId, int id, SponsorDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a sponsor of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a sponsor card.
        /// Request Flow: SponsorController.DeleteSponsor() -> ISponsorService.DeleteSponsorAsync() -> ISponsorRepository.DeleteSponsorAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls ISponsorRepository.DeleteSponsorAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSponsorAsync(int eventId, int id);

        /// <summary>
        /// Removes the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the logo field.
        /// Request Flow: SponsorController.DeleteSponsorLogo() -> ISponsorService.DeleteSponsorLogoAsync() -> ISponsorRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the file removed second; a failed file delete is logged, not shown.
        /// Repository Interaction: Calls ISponsorRepository.SetSponsorLogoAsync() with no file name.
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSponsorLogoAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
