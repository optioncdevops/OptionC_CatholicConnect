namespace CatholicConnect.Event.Infrastructure.Interfaces.PhotoGallery
{
    /// <summary>
    /// Repository interface for the photo gallery of an event in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_EventPhoto_Manage used by PhotoGalleryService; the row is written before the file is saved.
    /// </summary>
    public interface IPhotoGalleryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the photos of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Photo Gallery page.
        /// Request Flow: IPhotoGalleryService.GetPhotoListAsync() -> IPhotoGalleryRepository.GetPhotoListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (list) of Event.usp_EventPhoto_Manage (three result sets).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<EventContentPage<EventPhotoResult>?> GetPhotoListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads the file name of one photo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a photo through GetPhoto.
        /// Request Flow: IPhotoGalleryService.GetPhotoAsync() -> IPhotoGalleryRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A photo of another event or parish is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (get the file name) of Event.usp_EventPhoto_Manage.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> GetPhotoFileNameAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a photo row to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded photo before its file is saved.
        /// Request Flow: IPhotoGalleryService.UploadPhotosAsync() -> IPhotoGalleryRepository.AddPhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a missing event, a Completed event, a switched-off module and a photo beyond the limit of the event.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (add a photo) of Event.usp_EventPhoto_Manage.
        /// Response Details: The outcome row: the new photo id, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddPhotoAsync(int eventId, string fileName);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a photo row of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete a photo (also used to remove the row of a photo whose file could not be saved); the service removes the file afterwards.
        /// Request Flow: IPhotoGalleryService.DeletePhotoAsync() / UploadPhotosAsync() -> IPhotoGalleryRepository.DeletePhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event and a switched-off module and returns the file name to remove.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (delete a photo) of Event.usp_EventPhoto_Manage.
        /// Response Details: The outcome row: 1 with the file name, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeletePhotoAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
