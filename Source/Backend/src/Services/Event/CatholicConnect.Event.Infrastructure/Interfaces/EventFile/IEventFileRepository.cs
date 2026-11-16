namespace CatholicConnect.Event.Infrastructure.Interfaces.EventFile
{
    /// <summary>
    /// Repository interface for the event images and organizer logos of the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_EventImage_Manage used by EventFileService; the row is written before the file is saved.
    /// </summary>
    public interface IEventFileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the file name of one image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve an image through GetEventImage.
        /// Request Flow: IEventFileService.GetEventImageAsync() -> IEventFileRepository.GetImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An image of another parish's event is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (get image file name) of Event.usp_EventImage_Manage.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<EventFileResult> GetImageFileNameAsync(int eventId, int imageId);

        /// <summary>
        /// Reads the file name of the organizer logo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo through GetOrganizerLogo.
        /// Request Flow: IEventFileService.GetOrganizerLogoAsync() -> IEventFileRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A logo of another parish's event, or none, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (get logo file name) of Event.usp_EventImage_Manage.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<EventFileResult> GetLogoFileNameAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an image row to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded cover image before its file is saved.
        /// Request Flow: IEventFileService.UploadEventImagesAsync() -> IEventFileRepository.AddImageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event, a missing event and an eleventh image; the first image becomes the cover.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (add image) of Event.usp_EventImage_Manage.
        /// Response Details: The outcome row: the new image id, or a negative EventSaveStatus or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name.</param>
        /// <returns>The outcome row.</returns>
        Task<EventFileResult> AddImageAsync(int eventId, string fileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the organizer logo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded logo before its file is saved (or restore the previous one when the save failed).
        /// Request Flow: IEventFileService.UploadOrganizerLogoAsync() -> IEventFileRepository.SetLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event and a missing event and returns the previous file name.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (set logo) of Event.usp_EventImage_Manage.
        /// Response Details: The outcome row: Result 1 with the previous file name, or a code.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to clear the logo.</param>
        /// <returns>The outcome row.</returns>
        Task<EventFileResult> SetLogoAsync(int eventId, string? fileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an image row of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete a cover image; the service removes the file afterwards.
        /// Request Flow: IEventFileService.DeleteEventImageAsync() -> IEventFileRepository.DeleteImageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event, re-points the cover and returns the file name to remove.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (delete image) of Event.usp_EventImage_Manage.
        /// Response Details: The outcome row: Result 1 with the file name, or a code.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<EventFileResult> DeleteImageAsync(int eventId, int imageId);

        #endregion DELETE Methods
    }
}
