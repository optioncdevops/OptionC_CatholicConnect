namespace CatholicConnect.Event.Application.Contracts.PhotoGallery
{
    /// <summary>
    /// Service interface for the photo gallery of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Photo Gallery page (list, view a photo, upload, delete); every method answers a ResultArgs with an explicit status
    ///   code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IPhotoGalleryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the photos of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Photo Gallery page.
        /// Request Flow: PhotoGalleryController.GetPhotos() -> IPhotoGalleryService.GetPhotoListAsync() -> IPhotoGalleryRepository.GetPhotoListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IPhotoGalleryRepository.GetPhotoListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPhotoListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one photo of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo in the grid and the lightbox (the app loads it as a blob).
        /// Request Flow: PhotoGalleryController.GetPhoto() -> IPhotoGalleryService.GetPhotoAsync() -> IPhotoGalleryRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: A photo of another event or parish, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IPhotoGalleryRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads one or more photos to the gallery of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload page of the gallery.
        /// Request Flow: PhotoGalleryController.UploadPhotos() -> IPhotoGalleryService.UploadPhotosAsync() -> IPhotoGalleryRepository and IFileHandlerService.
        /// Validation Details: EventPhotosDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: For each file the row is written first and the file saved second; the limit of the event, a missing event, the Completed lock and the module
        /// switch stop the upload with their own message.
        /// Repository Interaction: Calls IPhotoGalleryRepository.AddPhotoAsync() and, after a failed save, DeletePhotoAsync().
        /// Response Details: Created with the new photo ids; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotosAsync(int eventId, EventPhotosDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one photo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a photo.
        /// Request Flow: PhotoGalleryController.DeletePhoto() -> IPhotoGalleryService.DeletePhotoAsync() -> IPhotoGalleryRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is deleted first and the file second; a failed file delete is logged, not shown.
        /// Repository Interaction: Calls IPhotoGalleryRepository.DeletePhotoAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePhotoAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
