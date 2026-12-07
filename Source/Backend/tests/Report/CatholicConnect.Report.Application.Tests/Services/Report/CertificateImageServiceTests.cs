namespace CatholicConnect.Report.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="CertificateImageService"/>: the parish logo and the parish priest's signature are read from their shared folders and attached to the
    /// certificate row; nothing is read without a file name; a named file that is missing, an empty shared-folder setting or an unreadable file is logged and
    /// the certificate is printed without that picture.
    /// </summary>
    public class CertificateImageServiceTests
    {
        private static readonly byte[] _logo = [0x89, 0x50, 0x4E, 0x47, 1];

        private static readonly byte[] _signature = [0x89, 0x50, 0x4E, 0x47, 2];

        private readonly FakeSharedFileReader _reader = new();

        private readonly RecordingLogger _logger = new();

        [Fact]
        public async Task AttachImagesAsync_BothFilesExist_AttachesTheLogoAndTheSignatureFromTheirFolders()
        {
            _reader.Files[(SharedFilePaths.ParishLogoFolder, "logo.png")] = _logo;
            _reader.Files[(SharedFilePaths.UserSignatureFolder, "sign.png")] = _signature;
            var certificate = new BaptismCertificateReportResult { LogoFileName = "logo.png", PastorSignatureFileName = "sign.png" };

            await Service().AttachImagesAsync(certificate);

            Assert.Same(_logo, certificate.ParishLogo);
            Assert.Same(_signature, certificate.PastorSignature);
            Assert.Empty(_logger.Entries);
        }

        [Fact]
        public async Task AttachImagesAsync_NoFileNamed_ReadsNothingAndLogsNothing()
        {
            var certificate = new MatrimonyCertificateReportResult();

            await Service().AttachImagesAsync(certificate);

            Assert.Null(certificate.ParishLogo);
            Assert.Null(certificate.PastorSignature);
            Assert.Empty(_logger.Entries);
        }

        [Fact]
        public async Task AttachImagesAsync_LogoFileMissing_LogsAWarningAndStillAttachesTheSignature()
        {
            _reader.Files[(SharedFilePaths.UserSignatureFolder, "sign.png")] = _signature;
            var certificate = new ConfirmationCertificateReportResult { LogoFileName = "gone.png", PastorSignatureFileName = "sign.png" };

            await Service().AttachImagesAsync(certificate);

            Assert.Null(certificate.ParishLogo);
            Assert.Same(_signature, certificate.PastorSignature);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(ReportLogMessages.CertificateLogoFileMissing, entry.Template);
            Assert.Contains("gone.png", entry.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task AttachImagesAsync_SignatureFileMissing_LogsAWarningAndStillAttachesTheLogo()
        {
            _reader.Files[(SharedFilePaths.ParishLogoFolder, "logo.png")] = _logo;
            var certificate = new HolyCommunionCertificateReportResult { LogoFileName = "logo.png", PastorSignatureFileName = "gone.png" };

            await Service().AttachImagesAsync(certificate);

            Assert.Same(_logo, certificate.ParishLogo);
            Assert.Null(certificate.PastorSignature);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(ReportLogMessages.CertificateSignatureFileMissing, entry.Template);
        }

        [Fact]
        public async Task AttachImagesAsync_SharedFolderNotConfigured_LogsAnErrorPerFileAndPrintsWithoutPictures()
        {
            _reader.Failure = new InvalidOperationException(ExceptionMessages.DocBasePathMissing.Replace("{0}", ApplicationFilePathSetting.SectionName, StringComparison.Ordinal));
            var certificate = new BaptismCertificateReportResult { LogoFileName = "logo.png", PastorSignatureFileName = "sign.png" };

            await Service().AttachImagesAsync(certificate);

            Assert.Null(certificate.ParishLogo);
            Assert.Null(certificate.PastorSignature);
            Assert.Equal(2, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Error, entry.Level));
            Assert.All(_logger.Entries, entry => Assert.Equal(ReportLogMessages.CertificateImageFolderNotConfigured, entry.Template));
            Assert.All(_logger.Entries, entry => Assert.Same(_reader.Failure, entry.Exception));
        }

        [Theory]
        [InlineData(typeof(IOException))]
        [InlineData(typeof(UnauthorizedAccessException))]
        public async Task AttachImagesAsync_FileUnreadable_LogsAWarningAndPrintsWithoutPictures(Type failureType)
        {
            _reader.Failure = (Exception)Activator.CreateInstance(failureType)!;
            var certificate = new BaptismCertificateReportResult { LogoFileName = "logo.png", PastorSignatureFileName = "sign.png" };

            await Service().AttachImagesAsync(certificate);

            Assert.Null(certificate.ParishLogo);
            Assert.Null(certificate.PastorSignature);
            Assert.Equal(2, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Warning, entry.Level));
            Assert.All(_logger.Entries, entry => Assert.Equal(ReportLogMessages.CertificateImageUnreadable, entry.Template));
        }

        [Fact]
        public async Task AttachImagesAsync_FolderOutsideTheRoot_Throws()
        {
            _reader.Failure = new ArgumentException(ExceptionMessages.PathOutsideBaseFolder);

            await Assert.ThrowsAsync<ArgumentException>(() => Service().AttachImagesAsync(new BaptismCertificateReportResult { LogoFileName = "logo.png" }));
        }

        [Fact]
        public async Task AttachImagesAsync_NullCertificate_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AttachImagesAsync(null!));
        }

        /// <summary>
        /// The service under test, for a signed-in user of parish 12.
        /// </summary>
        /// <returns>The service.</returns>
        private CertificateImageService Service()
        {
            return new CertificateImageService(_reader, new UserContextData { UserId = 7, RoleId = 3, ParishId = 12 }, _logger);
        }

        /// <summary>
        /// Hand-written fake of <see cref="ISharedFileReader"/>: answers the bytes of <see cref="Files"/> by folder and name, null for an unnamed or unknown file,
        /// or throws <see cref="Failure"/> for a named file.
        /// </summary>
        private sealed class FakeSharedFileReader: ISharedFileReader
        {
            /// <summary>Gets the stored files by folder and name.</summary>
            public Dictionary<(string Folder, string Name), byte[]> Files { get; } = [];

            /// <summary>Gets or sets the exception a read of a named file throws, or null.</summary>
            public Exception? Failure { get; set; }

            /// <summary>
            /// Answers the stored bytes, null, or throws <see cref="Failure"/>, like the real reader.
            /// </summary>
            /// <param name="directoryPath">The folder.</param>
            /// <param name="fileName">The file name.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>The bytes, or null.</returns>
            public Task<byte[]?> GetFileAsync(string directoryPath, string? fileName, CancellationToken cancellationToken = default)
            {
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return Task.FromResult<byte[]?>(null);
                }

                return Failure is not null ? throw Failure : Task.FromResult(Files.TryGetValue((directoryPath, fileName), out byte[]? bytes) ? bytes : null);
            }
        }

        /// <summary>
        /// A logger of <see cref="CertificateImageService"/> that records every entry: its level, template, formatted message and exception.
        /// </summary>
        private sealed class RecordingLogger: ILogger<CertificateImageService>
        {
            /// <summary>Gets the recorded entries.</summary>
            public List<(LogLevel Level, string Template, string Message, Exception? Exception)> Entries { get; } = [];

            /// <summary>
            /// Starts no scope.
            /// </summary>
            /// <typeparam name="TState">The scope state type.</typeparam>
            /// <param name="state">The scope state.</param>
            /// <returns>Null.</returns>
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            {
                return null;
            }

            /// <summary>
            /// Every level is enabled.
            /// </summary>
            /// <param name="logLevel">The level.</param>
            /// <returns>True.</returns>
            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            /// <summary>
            /// Records the entry with its original template.
            /// </summary>
            /// <typeparam name="TState">The state type.</typeparam>
            /// <param name="logLevel">The level.</param>
            /// <param name="eventId">The event id.</param>
            /// <param name="state">The state; it carries the template as {OriginalFormat}.</param>
            /// <param name="exception">The exception, or null.</param>
            /// <param name="formatter">Formats the message.</param>
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                ArgumentNullException.ThrowIfNull(formatter);
                string template = state is IEnumerable<KeyValuePair<string, object?>> values ? values.FirstOrDefault(value => value.Key == "{OriginalFormat}").Value as string ?? string.Empty : string.Empty;
                Entries.Add((logLevel, template, formatter(state, exception), exception));
            }
        }
    }
}
