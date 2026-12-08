namespace CatholicConnect.Unified.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="FileHandlerService"/>: every operation works inside the configured root, and nothing can leave it.
    /// Each test runs in its own temporary sandbox folder that is deleted afterwards; the root is a sub-folder of the sandbox,
    /// so files "outside the root" can be created and checked without touching anything else on the machine.
    /// </summary>
    public sealed class FileHandlerServiceTests: IDisposable
    {
        private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "sdbwg-files-" + Guid.NewGuid().ToString("N"));
        private readonly string _root;
        private readonly FileHandlerService _service;

        public FileHandlerServiceTests()
        {
            _root = Path.Combine(_sandbox, "root");
            _ = Directory.CreateDirectory(_root);
            _service = CreateService(_root);
        }

        public void Dispose()
        {
            Directory.Delete(_sandbox, true);
        }

        [Fact]
        public async Task SaveUniqueFileAsync_UploadedFile_SavesItUnderTheRootWithAGuidAndTimestampName()
        {
            using var content = Bytes("hello");
            var file = CreateFile(content, "report.txt");

            string path = await _service.SaveUniqueFileAsync(file, "docs");

            Assert.Equal(Path.Combine(_root, "docs"), Path.GetDirectoryName(path));
            Assert.Matches("^[0-9a-f]{32}_[0-9]{17}\\.txt$", Path.GetFileName(path));
            Assert.Equal("hello", await File.ReadAllTextAsync(path));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_WithNamePrefix_UsesThePrefixAndTheUploadedExtension()
        {
            using var content = Bytes("pdf bytes");
            var file = CreateFile(content, "scan.pdf");

            string path = await _service.SaveUniqueFileAsync(file, "docs", "invoice.docx");

            string name = Path.GetFileName(path);
            Assert.StartsWith("invoice_", name, StringComparison.Ordinal);
            Assert.EndsWith(".pdf", name, StringComparison.Ordinal);
            Assert.DoesNotContain("docx", name, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveUniqueFileAsync_PrefixWithFolderPart_IsReducedToItsNamePart()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "a.txt");

            string path = await _service.SaveUniqueFileAsync(file, "docs", Path.Combine("..", "..", "evil"));

            Assert.Equal(Path.Combine(_root, "docs"), Path.GetDirectoryName(path));
            Assert.StartsWith("evil_", Path.GetFileName(path), StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveUniqueFileAsync_ClientNameWithFolderPart_IsSavedInsideTheFolderUnderItsExtension()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, Path.Combine("..", "..", "evil.exe"));

            string path = await _service.SaveUniqueFileAsync(file, "docs");

            Assert.Equal(Path.Combine(_root, "docs"), Path.GetDirectoryName(path));
            Assert.EndsWith(".exe", path, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveUniqueFileAsync_FileWithoutExtension_IsSavedWithoutExtension()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "README");

            string path = await _service.SaveUniqueFileAsync(file, "docs");

            Assert.Equal(string.Empty, Path.GetExtension(path));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_TwoUploadsOfTheSameName_AreBothKept()
        {
            using var first = Bytes("one");
            using var second = Bytes("two");

            string firstPath = await _service.SaveUniqueFileAsync(CreateFile(first, "a.txt"), "docs");
            string secondPath = await _service.SaveUniqueFileAsync(CreateFile(second, "a.txt"), "docs");

            Assert.NotEqual(firstPath, secondPath);
            Assert.Equal("one", await File.ReadAllTextAsync(firstPath));
            Assert.Equal("two", await File.ReadAllTextAsync(secondPath));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_EmptyUpload_ThrowsArgumentExceptionWithTheCatalogText()
        {
            using var content = new MemoryStream();
            var file = CreateFile(content, "empty.txt");

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(file, "docs"));

            Assert.Equal("file", exception.ParamName);
            Assert.Contains(ExceptionMessages.FileInvalid, exception.Message, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(_root, "docs")));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_NullFile_ThrowsArgumentException()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(null!, "docs"));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_UploadWithBlankFileName_ThrowsArgumentException()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, " ");

            await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(file, "docs"));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_DirectoryOutsideTheRoot_IsRejectedAndNothingIsCreated()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "a.txt");

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(file, Path.Combine("..", "outside")));

            Assert.Equal("relativePath", exception.ParamName);
            Assert.Contains(ExceptionMessages.PathOutsideBaseFolder, exception.Message, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(_sandbox, "outside")));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_AbsoluteDirectoryOutsideTheRoot_IsRejected()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "a.txt");
            string absolute = Path.Combine(_sandbox, "absolute-target");

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(file, absolute));

            Assert.Contains(ExceptionMessages.PathOutsideBaseFolder, exception.Message, StringComparison.Ordinal);
            Assert.False(Directory.Exists(absolute));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_SiblingFolderWithTheSamePrefix_IsRejected()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "a.txt");

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(file, Path.Combine("..", "root-evil", "x")));

            Assert.Contains(ExceptionMessages.PathOutsideBaseFolder, exception.Message, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(_sandbox, "root-evil")));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_DirectoryThatLeavesAndComesBackIntoTheRoot_IsAllowed()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "a.txt");

            string path = await _service.SaveUniqueFileAsync(file, Path.Combine("docs", "..", "other"));

            Assert.Equal(Path.Combine(_root, "other"), Path.GetDirectoryName(path));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_RootConfiguredWithTrailingSeparator_Works()
        {
            var service = CreateService(_root + Path.DirectorySeparatorChar);
            using var content = Bytes("x");

            string path = await service.SaveUniqueFileAsync(CreateFile(content, "a.txt"), "docs");

            Assert.StartsWith(_root + Path.DirectorySeparatorChar, path, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task SaveUniqueFileAsync_StreamOverload_SavesTheContentWithTheGivenExtension()
        {
            using var content = Bytes("a,b,c");

            string path = await _service.SaveUniqueFileAsync(content, "exports", "budget", ".csv");

            Assert.StartsWith("budget_", Path.GetFileName(path), StringComparison.Ordinal);
            Assert.EndsWith(".csv", path, StringComparison.Ordinal);
            Assert.Equal("a,b,c", await File.ReadAllTextAsync(path));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_StreamOverloadExtensionWithoutDot_GetsTheDot()
        {
            using var content = Bytes("x");

            string path = await _service.SaveUniqueFileAsync(content, "exports", null, "xlsx");

            Assert.EndsWith(".xlsx", path, StringComparison.Ordinal);
            Assert.Matches("^[0-9a-f]{32}_[0-9]{17}\\.xlsx$", Path.GetFileName(path));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_StreamAtTheEnd_IsReadFromItsStart()
        {
            using var content = Bytes("whole content");
            content.Position = content.Length;

            string path = await _service.SaveUniqueFileAsync(content, "exports", "x", ".txt");

            Assert.Equal("whole content", await File.ReadAllTextAsync(path));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_EmptyStream_ThrowsArgumentExceptionWithTheCatalogText()
        {
            using var content = new MemoryStream();

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(content, "exports", "x", ".txt"));

            Assert.Equal("stream", exception.ParamName);
            Assert.Contains(ExceptionMessages.StreamEmpty, exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveUniqueFileAsync_NullStreamOrExtension_ThrowsArgumentNullException()
        {
            using var content = Bytes("x");

            await Assert.ThrowsAsync<ArgumentNullException>(() => _service.SaveUniqueFileAsync(null!, "exports", "x", ".txt"));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _service.SaveUniqueFileAsync(content, "exports", "x", null!));
        }

        [Fact]
        public async Task SaveUniqueFileAsync_StreamOverloadOutsideTheRoot_IsRejected()
        {
            using var content = Bytes("x");

            await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveUniqueFileAsync(content, Path.Combine("..", "outside"), "x", ".txt"));
        }

        [Fact]
        public async Task SaveFileWithOriginalNameAsync_UploadedFile_ReturnsTheNameWithATimestamp()
        {
            using var content = Bytes("pdf");

            string name = await _service.SaveFileWithOriginalNameAsync(CreateFile(content, "report.pdf"), "docs");

            Assert.Matches("^report_[0-9]{17}\\.pdf$", name);
            Assert.Equal("pdf", await File.ReadAllTextAsync(Path.Combine(_root, "docs", name)));
        }

        [Fact]
        public async Task SaveFileWithOriginalNameAsync_ClientNameWithFolderPart_IsReducedToItsNamePart()
        {
            using var content = Bytes("x");

            string name = await _service.SaveFileWithOriginalNameAsync(CreateFile(content, Path.Combine("..", "..", "report.pdf")), "docs");

            Assert.Matches("^report_[0-9]{17}\\.pdf$", name);
            Assert.True(File.Exists(Path.Combine(_root, "docs", name)));
        }

        [Fact]
        public async Task SaveFileWithOriginalNameAsync_DirectoryOutsideTheRoot_IsRejected()
        {
            using var content = Bytes("x");

            await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveFileWithOriginalNameAsync(CreateFile(content, "a.txt"), Path.Combine("..", "outside")));
        }

        [Fact]
        public async Task SaveFileAsAsync_FreeName_IsKept()
        {
            using var content = Bytes("one");

            string name = await _service.SaveFileAsAsync(CreateFile(content, "upload.bin"), "docs", "budget.xlsx");

            Assert.Equal("budget.xlsx", name);
            Assert.Equal("one", await File.ReadAllTextAsync(Path.Combine(_root, "docs", "budget.xlsx")));
        }

        [Fact]
        public async Task SaveFileAsAsync_NameAlreadyTaken_AddsANumberBeforeTheExtension()
        {
            using var first = Bytes("one");
            using var second = Bytes("two");
            using var third = Bytes("three");

            string firstName = await _service.SaveFileAsAsync(CreateFile(first, "u.bin"), "docs", "budget.xlsx");
            string secondName = await _service.SaveFileAsAsync(CreateFile(second, "u.bin"), "docs", "budget.xlsx");
            string thirdName = await _service.SaveFileAsAsync(CreateFile(third, "u.bin"), "docs", "budget.xlsx");

            Assert.Equal("budget.xlsx", firstName);
            Assert.Equal("budget-1.xlsx", secondName);
            Assert.Equal("budget-2.xlsx", thirdName);
            Assert.Equal("one", await File.ReadAllTextAsync(Path.Combine(_root, "docs", firstName)));
            Assert.Equal("two", await File.ReadAllTextAsync(Path.Combine(_root, "docs", secondName)));
            Assert.Equal("three", await File.ReadAllTextAsync(Path.Combine(_root, "docs", thirdName)));
        }

        [Fact]
        public async Task SaveFileAsAsync_NameWithFolderPart_IsReducedToItsNamePart()
        {
            using var content = Bytes("x");

            string name = await _service.SaveFileAsAsync(CreateFile(content, "u.bin"), "docs", Path.Combine("..", "..", "evil.exe"));

            Assert.Equal("evil.exe", name);
            Assert.True(File.Exists(Path.Combine(_root, "docs", "evil.exe")));
            Assert.False(File.Exists(Path.Combine(_sandbox, "evil.exe")));
        }

        [Fact]
        public async Task SaveFileAsAsync_NameWithoutAnyNamePart_BecomesFile()
        {
            using var content = Bytes("x");

            string name = await _service.SaveFileAsAsync(CreateFile(content, "u.bin"), "docs", Path.Combine("..", "..") + Path.DirectorySeparatorChar);

            Assert.Equal("file", name);
        }

        [Fact]
        public async Task SaveFileAsAsync_BlankName_ThrowsArgumentException()
        {
            using var content = Bytes("x");
            var file = CreateFile(content, "u.bin");

            await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveFileAsAsync(file, "docs", " "));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _service.SaveFileAsAsync(file, "docs", null!));
        }

        [Fact]
        public async Task SaveFileAsAsync_UploadThatWritesNothing_ThrowsIoExceptionAndLeavesNoFile()
        {
            var exception = await Assert.ThrowsAsync<IOException>(() => _service.SaveFileAsAsync(new HollowFile(), "docs", "hollow.txt"));

            Assert.Equal(ExceptionMessages.UploadWrittenEmpty.Replace("{0}", "hollow.txt", StringComparison.Ordinal), exception.Message);
            Assert.False(File.Exists(Path.Combine(_root, "docs", "hollow.txt")));
        }

        [Fact]
        public async Task ReplaceFileAsync_MissingFile_CreatesItAndItsFolder()
        {
            using var content = Bytes("fresh");

            string path = await _service.ReplaceFileAsync(CreateFile(content, "u.bin"), Path.Combine("templates", "letter.docx"));

            Assert.Equal(Path.Combine(_root, "templates", "letter.docx"), path);
            Assert.Equal("fresh", await File.ReadAllTextAsync(path));
        }

        [Fact]
        public async Task ReplaceFileAsync_ExistingFile_OverwritesItsContent()
        {
            string target = Path.Combine(_root, "letter.docx");
            await File.WriteAllTextAsync(target, "old and much longer content");
            using var content = Bytes("new");

            string path = await _service.ReplaceFileAsync(CreateFile(content, "u.bin"), "letter.docx");

            Assert.Equal(target, path);
            Assert.Equal("new", await File.ReadAllTextAsync(target));
        }

        [Fact]
        public async Task ReplaceFileAsync_PathOutsideTheRoot_IsRejectedAndTheOutsideFileIsKept()
        {
            string outside = Path.Combine(_sandbox, "outside.txt");
            await File.WriteAllTextAsync(outside, "keep me");
            using var content = Bytes("overwrite");

            await Assert.ThrowsAsync<ArgumentException>(() => _service.ReplaceFileAsync(CreateFile(content, "u.bin"), Path.Combine("..", "outside.txt")));

            Assert.Equal("keep me", await File.ReadAllTextAsync(outside));
        }

        [Fact]
        public async Task ReplaceFileAsync_EmptyUpload_ThrowsArgumentException()
        {
            using var content = new MemoryStream();

            await Assert.ThrowsAsync<ArgumentException>(() => _service.ReplaceFileAsync(CreateFile(content, "u.bin"), "letter.docx"));
        }

        [Fact]
        public async Task GetFileAsync_ExistingFile_ReturnsItsBytes()
        {
            string folder = Path.Combine(_root, "docs");
            _ = Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "data.bin"), [1, 2, 3]);

            byte[]? bytes = await _service.GetFileAsync("docs", "data.bin");

            byte[] expected = [1, 2, 3];
            Assert.Equal(expected, bytes);
        }

        [Fact]
        public async Task GetFileAsync_MissingFile_ReturnsNull()
        {
            Assert.Null(await _service.GetFileAsync("docs", "missing.bin"));
        }

        [Fact]
        public async Task GetFileAsync_EmptyFile_ReturnsNull()
        {
            string folder = Path.Combine(_root, "docs");
            _ = Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "empty.bin"), []);

            Assert.Null(await _service.GetFileAsync("docs", "empty.bin"));
        }

        [Fact]
        public async Task GetFileAsync_FileNameWithFolderPart_NeverReadsTheParentFolder()
        {
            await File.WriteAllTextAsync(Path.Combine(_root, "secret.txt"), "top secret");
            _ = Directory.CreateDirectory(Path.Combine(_root, "docs"));

            byte[]? bytes = await _service.GetFileAsync("docs", Path.Combine("..", "secret.txt"));

            Assert.Null(bytes);
        }

        [Fact]
        public async Task GetFileAsync_DirectoryOutsideTheRoot_IsRejected()
        {
            await File.WriteAllTextAsync(Path.Combine(_sandbox, "outside.txt"), "outside");

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _service.GetFileAsync("..", "outside.txt"));

            Assert.Contains(ExceptionMessages.PathOutsideBaseFolder, exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void DeleteFile_ExistingFile_DeletesItAndReturnsTrue()
        {
            string path = Path.Combine(_root, "old.txt");
            File.WriteAllText(path, "x");

            Assert.True(_service.DeleteFile("old.txt"));
            Assert.False(File.Exists(path));
        }

        [Fact]
        public void DeleteFile_MissingFile_ReturnsFalse()
        {
            Assert.False(_service.DeleteFile("missing.txt"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void DeleteFile_BlankPath_ThrowsArgumentException(string filePath)
        {
            Assert.Throws<ArgumentException>(() => _service.DeleteFile(filePath));
        }

        [Fact]
        public void DeleteFile_NullPath_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _service.DeleteFile(null!));
        }

        [Fact]
        public void DeleteFile_PathOutsideTheRoot_IsRejectedAndTheOutsideFileIsKept()
        {
            string outside = Path.Combine(_sandbox, "outside.txt");
            File.WriteAllText(outside, "keep me");

            var exception = Assert.Throws<ArgumentException>(() => _service.DeleteFile(Path.Combine("..", "outside.txt")));

            Assert.Contains(ExceptionMessages.PathOutsideBaseFolder, exception.Message, StringComparison.Ordinal);
            Assert.True(File.Exists(outside));
        }

        [Fact]
        public void DeleteFile_AbsolutePathOutsideTheRoot_IsRejectedAndTheOutsideFileIsKept()
        {
            string outside = Path.Combine(_sandbox, "outside-absolute.txt");
            File.WriteAllText(outside, "keep me");

            Assert.Throws<ArgumentException>(() => _service.DeleteFile(outside));

            Assert.True(File.Exists(outside));
        }

        [Fact]
        public void MoveFile_ExistingFile_MovesItAndReturnsItsName()
        {
            string source = Path.Combine(_root, "inbox", "a.txt");
            _ = Directory.CreateDirectory(Path.GetDirectoryName(source)!);
            File.WriteAllText(source, "payload");

            string? name = _service.MoveFile(Path.Combine("inbox", "a.txt"), "archive");

            Assert.Equal("a.txt", name);
            Assert.False(File.Exists(source));
            Assert.Equal("payload", File.ReadAllText(Path.Combine(_root, "archive", "a.txt")));
        }

        [Fact]
        public void MoveFile_NameTakenInTheDestination_AddsANumberBeforeTheExtension()
        {
            string source = Path.Combine(_root, "a.txt");
            File.WriteAllText(source, "new");
            _ = Directory.CreateDirectory(Path.Combine(_root, "archive"));
            File.WriteAllText(Path.Combine(_root, "archive", "a.txt"), "old");

            string? name = _service.MoveFile("a.txt", "archive");

            Assert.Equal("a-1.txt", name);
            Assert.Equal("old", File.ReadAllText(Path.Combine(_root, "archive", "a.txt")));
            Assert.Equal("new", File.ReadAllText(Path.Combine(_root, "archive", "a-1.txt")));
        }

        [Fact]
        public void MoveFile_MissingSource_ReturnsNullAndCreatesNoFolder()
        {
            Assert.Null(_service.MoveFile("missing.txt", "archive"));
            Assert.False(Directory.Exists(Path.Combine(_root, "archive")));
        }

        [Fact]
        public void MoveFile_SourceOutsideTheRoot_IsRejectedAndTheOutsideFileIsKept()
        {
            string outside = Path.Combine(_sandbox, "outside.txt");
            File.WriteAllText(outside, "keep me");

            Assert.Throws<ArgumentException>(() => _service.MoveFile(Path.Combine("..", "outside.txt"), "archive"));

            Assert.True(File.Exists(outside));
        }

        [Fact]
        public void MoveFile_DestinationOutsideTheRoot_IsRejectedAndTheSourceStaysPut()
        {
            string source = Path.Combine(_root, "a.txt");
            File.WriteAllText(source, "x");

            Assert.Throws<ArgumentException>(() => _service.MoveFile("a.txt", Path.Combine("..", "elsewhere")));

            Assert.True(File.Exists(source));
            Assert.False(Directory.Exists(Path.Combine(_sandbox, "elsewhere")));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AnyOperation_RootNotConfigured_ThrowsInvalidOperationExceptionNamingTheSetting(string docBasePath)
        {
            var service = CreateService(docBasePath);
            string expected = ExceptionMessages.DocBasePathMissing.Replace("{0}", ApplicationFilePathSetting.SectionName, StringComparison.Ordinal);

            Assert.Equal(expected, Assert.Throws<InvalidOperationException>(() => service.DeleteFile("a.txt")).Message);
            Assert.Equal(expected, Assert.Throws<InvalidOperationException>(() => service.MoveFile("a.txt", "b")).Message);
            Assert.Equal(expected, (await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetFileAsync("docs", "a.txt"))).Message);

            using var content = Bytes("x");
            Assert.Equal(expected, (await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveFileAsAsync(CreateFile(content, "u.bin"), "docs", "a.txt"))).Message);
        }

        [Fact]
        public async Task SaveFileAsAsync_PortalFolderSet_StoresUnderThePortalFolderOfTheCommonFolder()
        {
            var service = new FileHandlerService(Options.Create(new ApplicationFilePathSetting { DocBasePath = _root, PortalFolder = "Portal" }));
            using var content = Bytes("abc");

            _ = await service.SaveFileAsAsync(CreateFile(content, "u.txt"), "docs", "a.txt");

            Assert.True(File.Exists(Path.Combine(_root, "Portal", "docs", "a.txt")));
            Assert.Equal("abc", Encoding.UTF8.GetString(await service.GetFileAsync("docs", "a.txt") ?? []));
            Assert.False(File.Exists(Path.Combine(_root, "docs", "a.txt")));
        }

        [Theory]
        [InlineData("..")]
        [InlineData("a\\b")]
        [InlineData("a/b")]
        public void AnyOperation_PortalFolderNotASingleName_ThrowsInvalidOperationException(string portalFolder)
        {
            var service = new FileHandlerService(Options.Create(new ApplicationFilePathSetting { DocBasePath = _root, PortalFolder = portalFolder }));

            Assert.Equal(ExceptionMessages.PortalFolderInvalid, Assert.Throws<InvalidOperationException>(() => service.DeleteFile("a.txt")).Message);
        }

        private static FileHandlerService CreateService(string docBasePath)
        {
            return new FileHandlerService(Options.Create(new ApplicationFilePathSetting { DocBasePath = docBasePath }));
        }

        private static MemoryStream Bytes(string text)
        {
            return new MemoryStream(Encoding.UTF8.GetBytes(text));
        }

        private static FormFile CreateFile(MemoryStream content, string fileName)
        {
            return new FormFile(content, 0, content.Length, "file", fileName);
        }

        private sealed class HollowFile: IFormFile
        {
            public string ContentType => "text/plain";

            public string ContentDisposition => string.Empty;

            public IHeaderDictionary Headers => new HeaderDictionary();

            public long Length => 5;

            public string Name => "file";

            public string FileName => "hollow.txt";

            public Stream OpenReadStream()
            {
                return new MemoryStream();
            }

            public void CopyTo(Stream target)
            {
            }

            public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default)
            {
                return Task.CompletedTask;
            }
        }
    }
}
