namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Creates and reads signed, short-lived links to files under ApplicationFilePath:Doc_BasePath, so a browser can open a stored file by URL without the folder being public.
    /// </summary>
    public interface IFileLinkService
    {
        /// <summary>
        /// Creates a link to one file; call it only after the caller's right to the file has been checked.
        /// </summary>
        /// <param name="relativeFilePath">The path of the file relative to Doc_BasePath (either slash).</param>
        /// <returns>The relative path with forward slashes, the signed token and its expiry.</returns>
        FileLinkResult CreateLink(string relativeFilePath);

        /// <summary>
        /// Reads the relative path a token was created for.
        /// </summary>
        /// <param name="token">The token from the link.</param>
        /// <returns>The relative path with forward slashes, or null when the token is missing, changed or expired.</returns>
        string? ReadLink(string? token);
    }
}
