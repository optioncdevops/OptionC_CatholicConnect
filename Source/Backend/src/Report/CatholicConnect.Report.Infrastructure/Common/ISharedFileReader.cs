namespace CatholicConnect.Report.Infrastructure.Common
{
    /// <summary>
    /// Read-only access to the Diocese/Parish portal folder under the common document folder ({ApplicationFilePath:Doc_BasePath}\DPCommon). The Report service never saves, moves or deletes a file there.
    /// </summary>
    public interface ISharedFileReader
    {
        /// <summary>
        /// Reads a file of the shared folder.
        /// </summary>
        /// <param name="directoryPath">Folder, relative to the shared root (a SharedFilePaths constant).</param>
        /// <param name="fileName">Stored file name; null or blank when nothing is named, which reads nothing.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The content, or null when no file is named, or the file does not exist or is empty.</returns>
        /// <exception cref="ArgumentException">The folder would leave the shared root.</exception>
        /// <exception cref="InvalidOperationException">A file is named and ApplicationFilePath:Doc_BasePath is not configured.</exception>
        Task<byte[]?> GetFileAsync(string directoryPath, string? fileName, CancellationToken cancellationToken = default);
    }
}
