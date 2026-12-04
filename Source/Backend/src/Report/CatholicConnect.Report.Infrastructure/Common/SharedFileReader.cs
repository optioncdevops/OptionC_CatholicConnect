namespace CatholicConnect.Report.Infrastructure.Common
{
    /// <summary>
    /// File-system implementation of <see cref="ISharedFileReader"/>, rooted at the Diocese/Parish portal folder under the common document folder ({ApplicationFilePath:Doc_BasePath}\DPCommon): the read part of the shared FileHandlerService
    /// (GetFileAsync with its root guard), without any write, move or delete. The folder is resolved under the root and anything outside it is refused, and the
    /// file name is reduced to its name part, so a stored name such as "..\..\x.png" cannot leave the folder.
    /// </summary>
    /// <param name="options">The ApplicationFilePath settings (the common document folder).</param>
    public class SharedFileReader(IOptions<ApplicationFilePathSetting> options): ISharedFileReader
    {
        /// <summary>
        /// Reads a file of the shared folder into memory.
        /// </summary>
        /// <remarks>
        /// Nothing is read, and the setting is not needed, when no file is named. Otherwise the root must be configured, the folder must stay under the root and
        /// the file name is reduced to its name part with invalid characters replaced. A missing file and a zero-length file are both answered with null; any
        /// other failure of the file system (an unreadable folder, a locked file) is thrown to the caller.
        /// </remarks>
        /// <param name="directoryPath">Folder, relative to the shared root (a SharedFilePaths constant).</param>
        /// <param name="fileName">Stored file name; null or blank when nothing is named, which reads nothing.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The content, or null when no file is named, or the file does not exist or is empty.</returns>
        /// <exception cref="ArgumentException">The folder would leave the shared root.</exception>
        /// <exception cref="InvalidOperationException">A file is named and ApplicationFilePath:Doc_BasePath is not configured.</exception>
        public async Task<byte[]?> GetFileAsync(string directoryPath, string? fileName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            string basePath = options.Value.DocBasePath;
            if (string.IsNullOrWhiteSpace(basePath))
            {
                throw new InvalidOperationException(ExceptionMessages.DocBasePathMissing.Replace("{0}", ApplicationFilePathSetting.SectionName, StringComparison.Ordinal));
            }

            var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            string root = Path.GetFullPath(Path.Combine(basePath, ApplicationFilePathSetting.DPCommonPortalFolder));
            string folder = Path.GetFullPath(Path.Combine(root, directoryPath ?? string.Empty));
            string rootWithSeparator = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
            if (!folder.StartsWith(rootWithSeparator, pathComparison) && !string.Equals(folder, root, pathComparison))
            {
                throw new ArgumentException(ExceptionMessages.PathOutsideBaseFolder, nameof(directoryPath));
            }

            string name = Path.GetInvalidFileNameChars().Aggregate(Path.GetFileName(fileName), (current, invalid) => current.Replace(invalid, '_'));
            string fullPath = Path.Combine(folder, name.Length == 0 ? "file" : name);
            if (!File.Exists(fullPath))
            {
                return null;
            }

            byte[] bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
            return bytes.Length == 0 ? null : bytes;
        }
    }
}
