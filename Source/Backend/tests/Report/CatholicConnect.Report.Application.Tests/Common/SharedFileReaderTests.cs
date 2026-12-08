namespace CatholicConnect.Report.Application.Tests.Common
{
    /// <summary>
    /// Tests for <see cref="SharedFileReader"/> (Infrastructure Common, read-only): a stored file is read; no name reads nothing, even without the setting; a missing
    /// or empty file gives null; an empty setting is a configuration fault; a folder outside the root is refused and a file name cannot leave its folder. Each test
    /// works in its own temporary folder, removed afterwards.
    /// </summary>
    public sealed class SharedFileReaderTests: IDisposable
    {
        private readonly string _workFolder = Path.Combine(Path.GetTempPath(), "ReportSharedFileReaderTests", Guid.NewGuid().ToString("N"));

        private readonly string _root;

        /// <summary>
        /// Creates the DPCommon portal folder (with the logo folder) inside the temporary work folder, which stands for the common document folder.
        /// </summary>
        public SharedFileReaderTests()
        {
            _root = Path.Combine(_workFolder, "DPCommon");
            _ = Directory.CreateDirectory(Path.Combine(_root, "Parishes", "Logos"));
        }

        [Fact]
        public async Task GetFileAsync_FileExists_ReturnsItsBytes()
        {
            byte[] logo = [1, 2, 3];
            await File.WriteAllBytesAsync(Path.Combine(_root, "Parishes", "Logos", "logo.png"), logo);

            byte[]? bytes = await Reader(_workFolder).GetFileAsync(SharedFilePaths.ParishLogoFolder, "logo.png");

            Assert.Equal(logo, bytes);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetFileAsync_NoFileNamed_ReturnsNullWithoutNeedingTheSetting(string? fileName)
        {
            byte[]? bytes = await Reader(string.Empty).GetFileAsync(SharedFilePaths.ParishLogoFolder, fileName);

            Assert.Null(bytes);
        }

        [Fact]
        public async Task GetFileAsync_FileMissing_ReturnsNull()
        {
            byte[]? bytes = await Reader(_workFolder).GetFileAsync(SharedFilePaths.UserSignatureFolder, "missing.png");

            Assert.Null(bytes);
        }

        [Fact]
        public async Task GetFileAsync_FileEmpty_ReturnsNull()
        {
            await File.WriteAllBytesAsync(Path.Combine(_root, "Parishes", "Logos", "empty.png"), []);

            byte[]? bytes = await Reader(_workFolder).GetFileAsync(SharedFilePaths.ParishLogoFolder, "empty.png");

            Assert.Null(bytes);
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public async Task GetFileAsync_SettingEmpty_ThrowsWithTheSettingName(string basePath)
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Reader(basePath).GetFileAsync(SharedFilePaths.ParishLogoFolder, "logo.png"));

            Assert.Equal("ApplicationFilePath:Doc_BasePath is not configured.", exception.Message);
        }

        [Theory]
        [InlineData("..")]
        [InlineData("../Report")]
        [InlineData(@"Parishes\..\..\Report")]
        public async Task GetFileAsync_FolderOutsideTheRoot_IsRefused(string directoryPath)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => Reader(_workFolder).GetFileAsync(directoryPath, "logo.png"));
        }

        [Theory]
        [InlineData(@"..\..\secret.png")]
        [InlineData("../../secret.png")]
        public async Task GetFileAsync_FileNameWithFolders_StaysInItsFolder(string fileName)
        {
            await File.WriteAllBytesAsync(Path.Combine(_workFolder, "secret.png"), [9]);
            await File.WriteAllBytesAsync(Path.Combine(_root, "Parishes", "Logos", "secret.png"), [4]);

            byte[]? bytes = await Reader(_workFolder).GetFileAsync(SharedFilePaths.ParishLogoFolder, fileName);

            Assert.Equal([4], bytes);
        }

        /// <summary>
        /// Removes the temporary work folder.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(_workFolder))
            {
                Directory.Delete(_workFolder, recursive: true);
            }
        }

        /// <summary>
        /// The reader over a common document folder (it reads the DPCommon portal folder under it).
        /// </summary>
        /// <param name="basePath">The ApplicationFilePath:Doc_BasePath value.</param>
        /// <returns>The reader.</returns>
        private static SharedFileReader Reader(string basePath)
        {
            return new SharedFileReader(Options.Create(new ApplicationFilePathSetting { DocBasePath = basePath }));
        }
    }
}
