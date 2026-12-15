namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishSettingRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeParishSettingRepository: IParishSettingRepository
    {
        /// <summary>Gets or sets the settings answered by GetSettingAsync.</summary>
        public ParishSettingDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the file names answered by GetBannerFileAsync.</summary>
        public BannerFileResult? BannerFile { get; set; }

        /// <summary>Gets or sets the outcome answered by SaveSettingAsync and AddBannerAsync.</summary>
        public ParishSettingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by DeleteBannerAsync.</summary>
        public BannerDeleteResult DeleteOutcome { get; set; } = new() { Result = 1, StoredFileName = "old.png" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the banner identifier received by the last read or delete.</summary>
        public int ReceivedBannerId { get; private set; }

        /// <summary>Gets the settings received by the last SaveSettingAsync call.</summary>
        public ParishSettingDTO? ReceivedSetting { get; private set; }

        /// <summary>Gets the original file name received by the last AddBannerAsync call.</summary>
        public string? ReceivedOriginalFileName { get; private set; }

        /// <summary>Gets the stored file name received by the last AddBannerAsync call.</summary>
        public string? ReceivedStoredFileName { get; private set; }

        /// <summary>Counts the call and returns the configured settings.</summary>
        /// <returns>The configured settings.</returns>
        public Task<ParishSettingDetailResult?> GetSettingAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Detail);
        }

        /// <summary>Records the banner and returns the configured file names.</summary>
        /// <param name="bannerId">The banner.</param>
        /// <returns>The configured file names.</returns>
        public Task<BannerFileResult?> GetBannerFileAsync(int bannerId)
        {
            Calls++;
            ReceivedBannerId = bannerId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(BannerFile);
        }

        /// <summary>Records the names and returns the configured outcome.</summary>
        /// <param name="originalFileName">The uploaded name.</param>
        /// <param name="storedFileName">The stored name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishSettingSaveResult> AddBannerAsync(string originalFileName, string storedFileName)
        {
            Calls++;
            ReceivedOriginalFileName = originalFileName;
            ReceivedStoredFileName = storedFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the settings and returns the configured outcome.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishSettingSaveResult> SaveSettingAsync(ParishSettingDTO input)
        {
            Calls++;
            ReceivedSetting = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the banner and returns the configured delete outcome.</summary>
        /// <param name="bannerId">The banner.</param>
        /// <returns>The configured outcome.</returns>
        public Task<BannerDeleteResult> DeleteBannerAsync(int bannerId)
        {
            Calls++;
            ReceivedBannerId = bannerId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(DeleteOutcome);
        }
    }

    /// <summary>
    /// In-memory fake of IFileHandlerService: keeps the saved files by relative path and records the deleted ones.
    /// </summary>
    public sealed class FakeFileHandlerService: IFileHandlerService
    {
        /// <summary>Gets the saved files by relative path.</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the relative paths passed to DeleteFile, in order.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Gets or sets a value indicating whether DeleteFile throws.</summary>
        public bool DeleteThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether the save throws.</summary>
        public bool SaveThrows { get; set; }

        /// <summary>Not used by the Parish services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Stores a copy of the stream under "{folder}/{fileName or copy}-{n}{extension}" (the certificate template copy), or throws when SaveThrows is set.</summary>
        /// <param name="stream">The stream.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The path of the stored file, as the real service returns a full path.</returns>
        public async Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentNullException.ThrowIfNull(fileExtension);
            if (SaveThrows)
            {
                throw new IOException("test");
            }

            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy, cancellationToken);
            string name = $"{fileName ?? "copy"}-{Files.Count + 1}{(fileExtension.StartsWith('.') ? fileExtension : "." + fileExtension)}";
            Files[$"{directoryPath}/{name}"] = copy.ToArray();
            return $"{directoryPath}/{name}";
        }

        /// <summary>Not used by the Parish services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Stores the content of the file under the folder and name.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The name.</returns>
        public async Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            if (SaveThrows)
            {
                throw new IOException("test");
            }

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);
            Files[$"{directoryPath}/{fileName}"] = stream.ToArray();
            return fileName;
        }

        /// <summary>Not used by the Parish services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Reads a stored file.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The content, or null when it was not stored.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue($"{directoryPath}/{fileName}", out byte[]? content) ? content : null);
        }

        /// <summary>Records the deletion and removes the file.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>True when a file was removed.</returns>
        public bool DeleteFile(string filePath)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            if (DeleteThrows)
            {
                throw new IOException("test");
            }

            string normalized = filePath.Replace('\\', '/');
            Deleted.Add(normalized);
            return Files.Remove(normalized);
        }

        /// <summary>Not used by the Parish services.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The target folder.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }
}
