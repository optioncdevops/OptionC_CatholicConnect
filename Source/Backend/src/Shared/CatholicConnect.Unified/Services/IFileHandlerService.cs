namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Stores, reads, moves and deletes uploaded files under the folder configured in ApplicationFilePath:Doc_BasePath.
    /// Every folder and file argument is a path relative to that root; a path that would leave the root is rejected
    /// with an ArgumentException.
    /// </summary>
    public interface IFileHandlerService
    {
        /// <summary>
        /// Saves an uploaded file under a unique name ("{fileName or GUID}_{UTC timestamp}{extension}").
        /// </summary>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="fileName">Optional name prefix; a GUID is used when blank.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The full path of the saved file.</returns>
        Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Saves a stream under a unique name ("{fileName or GUID}_{UTC timestamp}{extension}").
        /// </summary>
        /// <param name="stream">The content; it must not be empty and is read from its start.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="fileName">Optional name prefix; a GUID is used when blank.</param>
        /// <param name="fileExtension">Extension with or without the dot.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The full path of the saved file.</returns>
        Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default);

        /// <summary>
        /// Saves an uploaded file keeping its own name plus a timestamp ("{name}_{yyyyMMddHHmmss}{extension}").
        /// </summary>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The name of the saved file (without folder).</returns>
        Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Saves an uploaded file under the given name; when that name is taken, "-1", "-2", ... is added before the extension.
        /// </summary>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="directoryPath">Target folder, relative to the root; it is created when missing.</param>
        /// <param name="fileName">Wanted file name (any folder part is ignored).</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The name the file was saved under.</returns>
        Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Overwrites a file (or creates it) with an uploaded file.
        /// </summary>
        /// <param name="file">The uploaded file; it must not be empty.</param>
        /// <param name="filePath">Path of the file to replace, relative to the root.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        /// <returns>The full path of the file.</returns>
        Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads a file.
        /// </summary>
        /// <param name="directoryPath">Folder, relative to the root.</param>
        /// <param name="fileName">File name.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The content, or null when the file does not exist or is empty.</returns>
        Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a file.
        /// </summary>
        /// <param name="filePath">Path of the file, relative to the root.</param>
        /// <returns>True when a file was deleted; false when it did not exist.</returns>
        bool DeleteFile(string filePath);

        /// <summary>
        /// Moves a file to another folder; when the name is taken there, "-1", "-2", ... is added before the extension.
        /// </summary>
        /// <param name="sourcePath">Path of the file, relative to the root.</param>
        /// <param name="destinationDirectory">Target folder, relative to the root; it is created when missing.</param>
        /// <returns>The name the file now has, or null when the source does not exist.</returns>
        string? MoveFile(string sourcePath, string destinationDirectory);
    }
}
