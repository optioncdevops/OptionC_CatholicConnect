namespace CatholicConnect.Unified.Models
{
    /// <summary>
    /// A signed, short-lived link to one stored file: the browser joins its document base URL, the relative path and the token (IFileLinkService), and the service host
    /// answers that URL only while the token is valid and names the same path (FileLinkExtension.MapFileLinks). Created only after the service has checked the caller's right.
    /// </summary>
    public class FileLinkResult
    {
        /// <summary>
        /// Gets or sets the path of the file relative to ApplicationFilePath:Doc_BasePath, with forward slashes (for example Seminary/Application/Documents/1/abc.pdf).
        /// </summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the signed token sent back as the token query value; it carries the relative path and its expiry and cannot be changed without the server's key.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the token stops working (UTC).
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }
}
