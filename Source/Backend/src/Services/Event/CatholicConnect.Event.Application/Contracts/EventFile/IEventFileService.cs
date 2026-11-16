namespace CatholicConnect.Event.Application.Contracts.EventFile
{
    /// <summary>
    /// Service contract for the cover images and organizer logos of the Event microservice.
    /// Acts as the business-logic layer between EventFileController and IEventFileRepository.
    /// Responsibility:
    /// - Declares the upload, delete and serve operations; files live under the service file root, named by the server.
    /// </summary>
    public interface IEventFileService
    {
        #region GET Methods

        /// <summary>
        /// Returns one cover image of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a cover image; the browser never receives a path.
        /// Request Flow: EventFileController.GetEventImage() -> IEventFileService.GetEventImageAsync() -> IEventFileRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only; an image of another parish, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IEventFileRepository.GetImageFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetEventImageAsync(int eventId, int imageId);

        /// <summary>
        /// Returns the organizer logo of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the organizer logo.
        /// Request Flow: EventFileController.GetOrganizerLogo() -> IEventFileService.GetOrganizerLogoAsync() -> IEventFileRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only; no logo, another parish or a missing file answers NotFound.
        /// Repository Interaction: Calls IEventFileRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetOrganizerLogoAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads one or more cover images of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cover Images card of the edit page.
        /// Request Flow: EventFileController.UploadEventImages() -> IEventFileService.UploadEventImagesAsync() -> IEventFileRepository.AddImageAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventImagesDTOValidator ran before the action (type, signature, size, count).
        /// Business Logic: For each file the row is written first and the file saved second; a failed save removes the row; the limit of 10 images and the Completed lock come from the procedure.
        /// Repository Interaction: Calls IEventFileRepository.AddImageAsync() and, after a failed save, DeleteImageAsync().
        /// Response Details: Created with the new image ids; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadEventImagesAsync(int eventId, EventImagesDTO input);

        /// <summary>
        /// Uploads the organizer logo of an event, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organizer Logo card of the edit page.
        /// Request Flow: EventFileController.UploadOrganizerLogo() -> IEventFileService.UploadOrganizerLogoAsync() -> IEventFileRepository.SetLogoAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: EventLogoDTOValidator ran before the action (type, signature, size).
        /// Business Logic: The row is written first and the file saved second; a failed save restores the previous logo; the previous file is removed after a success.
        /// Repository Interaction: Calls IEventFileRepository.SetLogoAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadOrganizerLogoAsync(int eventId, EventLogoDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one cover image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an image.
        /// Request Flow: EventFileController.DeleteEventImage() -> IEventFileService.DeleteEventImageAsync() -> IEventFileRepository.DeleteImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is deleted first and the file second; a failed file delete is logged, not shown.
        /// Repository Interaction: Calls IEventFileRepository.DeleteImageAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteEventImageAsync(int eventId, int imageId);

        #endregion DELETE Methods
    }
}
