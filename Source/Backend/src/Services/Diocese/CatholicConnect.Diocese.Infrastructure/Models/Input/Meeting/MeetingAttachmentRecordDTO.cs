namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Meeting
{
    /// <summary>
    /// What the repository stores about one uploaded attachment once the service has written the file: the meeting, the client's file name (shown only), the generated stored
    /// name under the meeting folder and the size. Built by MeetingService, never bound from a request.
    /// </summary>
    public class MeetingAttachmentRecordDTO
    {
        /// <summary>
        /// Gets or sets the meeting the attachment belongs to.
        /// </summary>
        public int MeetingId { get; set; }

        /// <summary>
        /// Gets or sets the file name the client uploaded (shown, never used as a path).
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the generated name of the stored file.
        /// </summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size in bytes.
        /// </summary>
        public int SizeBytes { get; set; }
    }
}
