namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Hand-written stub of IFileHandlerService for the access tests: the real AuthenticationService needs one in its constructor, but the access check never touches a file,
    /// so every member refuses the call.
    /// </summary>
    public sealed class UnusedFileHandlerService: IFileHandlerService
    {
        /// <summary>Not used by the access check.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="stream">The stream.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public bool DeleteFile(string filePath)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The target folder.</param>
        /// <returns>Nothing: this stub does not support the call.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }
}
