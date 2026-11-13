namespace CatholicConnect.Unified.Models
{
    /// <summary>
    /// The bytes of a stored file that a service hands to its controller as ResultArgs.ResultData, so the action can answer with the file itself
    /// (BaseController.ApiFileResultArgs) instead of the JSON envelope. The browser never receives a path (backend-api-standards rule 0.18).
    /// </summary>
    public class FileDownloadResult
    {
        /// <summary>
        /// Gets or sets the content of the file.
        /// </summary>
        public byte[] Content { get; set; } = [];

        /// <summary>
        /// Gets or sets the media type the file is served with, for example image/png.
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the download file name sent in Content-Disposition (for example a generated template); empty for a file the browser shows inline, such as an image.
        /// </summary>
        public string FileName { get; set; } = string.Empty;
    }
}
