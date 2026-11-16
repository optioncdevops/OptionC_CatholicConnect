namespace CatholicConnect.Event.Infrastructure.Models.Input.PhotoGallery
{
    /// <summary>
    /// Input DTO of the photo gallery upload: one to ten image files (the multipart part "files"). The event is the eventId of the query string.
    /// </summary>
    public class EventPhotosDTO
    {
        /// <summary>
        /// Gets or sets the uploaded files (PNG or JPEG, at most 5 MB each and 9 MB together).
        /// </summary>
        public List<IFormFile> Files { get; set; } = [];
    }
}
