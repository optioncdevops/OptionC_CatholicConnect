namespace CatholicConnect.Event.Infrastructure.Models.Input.Budget
{
    /// <summary>
    /// The stored attachment of an expense as the service sets it after saving the file: the server-chosen file name and the original name (both null remove it).
    /// Not bound from a request.
    /// </summary>
    public class StoredAttachmentDTO
    {
        /// <summary>
        /// Gets or sets the server-chosen file name under the expense folder, or null.
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// Gets or sets the original file name shown on download, or null.
        /// </summary>
        public string? AttachmentName { get; set; }
    }
}
