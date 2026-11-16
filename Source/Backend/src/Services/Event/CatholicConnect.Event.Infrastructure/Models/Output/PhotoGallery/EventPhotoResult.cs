namespace CatholicConnect.Event.Infrastructure.Models.Output.PhotoGallery
{
    /// <summary>
    /// One photo of the gallery of an event (Event.usp_EventPhoto_Manage ActionId 4); the bytes come from PhotoGalleryController.GetPhoto.
    /// </summary>
    public class EventPhotoResult
    {
        /// <summary>
        /// Gets or sets the photo identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen file name (a GUID and the extension; never the name the client sent).
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the photo was uploaded (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
