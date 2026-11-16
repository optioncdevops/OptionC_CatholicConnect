namespace CatholicConnect.Event.Infrastructure.Models.Input.EventFile
{
    /// <summary>
    /// Input DTO of the cover image upload: one to ten image files (the multipart part "files"). The event is the eventId of the query string.
    /// </summary>
    public class EventImagesDTO
    {
        /// <summary>
        /// Gets or sets the uploaded files (PNG or JPEG, at most 2 MB each).
        /// </summary>
        public List<IFormFile> Files { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of the organizer logo upload: one image file (the multipart part "file"). The event is the eventId of the query string.
    /// </summary>
    public class EventLogoDTO
    {
        /// <summary>
        /// Gets or sets the uploaded file (PNG or JPEG, at most 1 MB), or null when none was sent.
        /// </summary>
        public IFormFile? File { get; set; }
    }
}
