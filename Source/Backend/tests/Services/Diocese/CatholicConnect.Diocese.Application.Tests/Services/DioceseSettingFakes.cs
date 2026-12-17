namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDioceseSettingRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeDioceseSettingRepository: IDioceseSettingRepository
    {
        /// <summary>Gets or sets the settings answered by GetSettingAsync.</summary>
        public DioceseSettingDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the file names answered by GetBannerFileAsync.</summary>
        public BannerFileResult? BannerFile { get; set; }

        /// <summary>Gets or sets the outcome answered by SaveSettingAsync and AddBannerAsync.</summary>
        public DioceseSettingSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by DeleteBannerAsync.</summary>
        public DioceseFileOutcomeResult DeleteOutcome { get; set; } = new() { Result = 1, StoredFileName = "old.png" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the banner identifier received by the last read or delete.</summary>
        public int ReceivedBannerId { get; private set; }

        /// <summary>Gets the settings received by the last SaveSettingAsync call.</summary>
        public DioceseSettingDTO? ReceivedSetting { get; private set; }

        /// <summary>Gets the original file name received by the last AddBannerAsync call.</summary>
        public string? ReceivedOriginalFileName { get; private set; }

        /// <summary>Gets the stored file name received by the last AddBannerAsync call.</summary>
        public string? ReceivedStoredFileName { get; private set; }
        /// <summary>Gets or sets the stored file names GetImageFilesAsync answers.</summary>
        public DioceseImageFilesResult? ImageFiles { get; set; }

        /// <summary>Gets or sets the outcome SaveLogoAsync and SaveSignatureAsync answer.</summary>
        public DioceseFileOutcomeResult ImageOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets the stored file name SaveLogoAsync received.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Gets the stored file name SaveSignatureAsync received.</summary>
        public string? ReceivedSignatureFileName { get; private set; }

        /// <summary>Records GetImageFilesAsync.</summary>
        /// <returns>The configured file names, or throws when Throws is set.</returns>
        public Task<DioceseImageFilesResult?> GetImageFilesAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ImageFiles);
        }

        /// <summary>Records SaveLogoAsync.</summary>
        /// <param name="storedFileName">The stored file name.</param>
        /// <returns>The configured outcome, or throws when Throws is set.</returns>
        public Task<DioceseFileOutcomeResult> SaveLogoAsync(string storedFileName)
        {
            Calls++;
            ReceivedLogoFileName = storedFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ImageOutcome);
        }

        /// <summary>Records SaveSignatureAsync.</summary>
        /// <param name="storedFileName">The stored file name.</param>
        /// <returns>The configured outcome, or throws when Throws is set.</returns>
        public Task<DioceseFileOutcomeResult> SaveSignatureAsync(string storedFileName)
        {
            Calls++;
            ReceivedSignatureFileName = storedFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ImageOutcome);
        }

        /// <summary>Gets or sets the time zone answered by GetTimeZoneAsync.</summary>
        public DioceseTimeZoneResult? Zone { get; set; } = new();

        /// <summary>Gets the time zone received by the last SaveTimeZoneAsync call.</summary>
        public DioceseTimeZoneDTO? ReceivedZone { get; private set; }

        /// <summary>Counts the call and returns the configured time zone.</summary>
        /// <returns>The configured time zone.</returns>
        public Task<DioceseTimeZoneResult?> GetTimeZoneAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Zone);
        }

        /// <summary>Records the time zone and returns the configured outcome.</summary>
        /// <param name="input">The zone.</param>
        /// <returns>The configured outcome.</returns>
        public Task<DioceseSettingSaveResult> SaveTimeZoneAsync(DioceseTimeZoneDTO input)
        {
            ReceivedZone = input;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts the call and returns the configured settings.</summary>
        /// <returns>The configured settings.</returns>
        public Task<DioceseSettingDetailResult?> GetSettingAsync()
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
        public Task<DioceseSettingSaveResult> AddBannerAsync(string originalFileName, string storedFileName)
        {
            Calls++;
            ReceivedOriginalFileName = originalFileName;
            ReceivedStoredFileName = storedFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the settings and returns the configured outcome.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured outcome.</returns>
        public Task<DioceseSettingSaveResult> SaveSettingAsync(DioceseSettingDTO input)
        {
            Calls++;
            ReceivedSetting = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the banner and returns the configured delete outcome.</summary>
        /// <param name="bannerId">The banner.</param>
        /// <returns>The configured outcome.</returns>
        public Task<DioceseFileOutcomeResult> DeleteBannerAsync(int bannerId)
        {
            Calls++;
            ReceivedBannerId = bannerId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(DeleteOutcome);
        }

        /// <summary>Gets the number of DeleteLogoAsync calls.</summary>
        public int DeleteLogoCalls { get; private set; }

        /// <summary>Gets the number of DeleteSignatureAsync calls.</summary>
        public int DeleteSignatureCalls { get; private set; }

        /// <summary>Records DeleteLogoAsync and returns the configured delete outcome.</summary>
        /// <returns>The configured outcome, or throws when Throws is set.</returns>
        public Task<DioceseFileOutcomeResult> DeleteLogoAsync()
        {
            Calls++;
            DeleteLogoCalls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(DeleteOutcome);
        }

        /// <summary>Records DeleteSignatureAsync and returns the configured delete outcome.</summary>
        /// <returns>The configured outcome, or throws when Throws is set.</returns>
        public Task<DioceseFileOutcomeResult> DeleteSignatureAsync()
        {
            Calls++;
            DeleteSignatureCalls++;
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

        /// <summary>Stores the content of the stream under the folder and a unique name, as the real service does, and answers a full path under a fake root.</summary>
        /// <param name="stream">The stream.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name prefix, or null for a GUID.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The full path of the stored file.</returns>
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
            string name = $"{fileName ?? Guid.NewGuid().ToString("N")}_unique{(fileExtension.StartsWith('.') ? fileExtension : $".{fileExtension}")}";
            Files[$"{directoryPath}/{name}"] = copy.ToArray();
            return $"C:/root/{directoryPath}/{name}";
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
