namespace CatholicConnect.JobPortal.Application.Tests.Services.Employer
{
    /// <summary>
    /// Hand-written fake of IEmployerRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeEmployerRepository: IEmployerRepository
    {
        /// <summary>Gets or sets the employer profile of the poster's unit (null = not a poster).</summary>
        public EmployerResult? Employer { get; set; }

        /// <summary>Gets or sets the answer of the save and of the logo write.</summary>
        public JobManageResult Answer { get; set; } = new() { Result = (int)JobManageStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the profile the save received.</summary>
        public EmployerDTO? Saved { get; private set; }

        /// <summary>Gets the logo file names written, in order (null = removed).</summary>
        public List<string?> LogoWrites { get; } = [];

        /// <summary>Answers the configured profile.</summary>
        /// <returns>The profile, or null.</returns>
        public Task<EmployerResult?> GetEmployerAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Employer);
        }

        /// <summary>Records the save and answers the configured result.</summary>
        /// <param name="input">The profile.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> SaveEmployerAsync(EmployerDTO input)
        {
            Saved = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the logo write and answers the configured result.</summary>
        /// <param name="fileName">The new file name, or null to remove the logo.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> SetEmployerLogoAsync(string? fileName)
        {
            LogoWrites.Add(fileName);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="EmployerService"/>: the profile of the poster's unit, the About text made safe, and the logo file kept in step with the database (the
    /// new file kept and the old one removed on success, the new file removed on a refusal or an error).
    /// </summary>
    public class EmployerServiceTests
    {
        /// <summary>The fake repository of the test.</summary>
        private readonly FakeEmployerRepository _repository = new();

        /// <summary>The fake file store of the test.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>Creates the service under test with the fakes of the test, signed in as account 7.</summary>
        /// <returns>The service.</returns>
        private EmployerService Service()
        {
            return new EmployerService(_repository, _files, new UserContextData { UserId = 7 }, NullLogger<EmployerService>.Instance);
        }

        /// <summary>Builds an uploaded logo.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The upload.</returns>
        private static FormFile Upload(string name)
        {
            byte[] content = [1, 2, 3];
            return new FormFile(new MemoryStream(content), 0, content.Length, "File", name);
        }

        [Fact]
        public async Task GetEmployerAsync_Poster_ReturnsTheProfile()
        {
            _repository.Employer = new EmployerResult { UnitKind = 2, UnitId = 12, UnitName = "St. Example Parish" };

            var result = await Service().GetEmployerAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Employer, result.ResultData);
        }

        [Fact]
        public async Task GetEmployerAsync_NotAPoster_ReturnsForbidden()
        {
            var result = await Service().GetEmployerAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.PosterOnly, result.StatusMessage);
        }

        [Fact]
        public async Task GetEmployerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEmployerAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("logo.png", "image/png")]
        [InlineData("logo.webp", "image/webp")]
        [InlineData("logo.jpg", "image/jpeg")]
        [InlineData("logo.jpeg", "image/jpeg")]
        public async Task GetEmployerLogoAsync_LogoStored_ReturnsItWithTheContentTypeOfItsExtension(string fileName, string contentType)
        {
            _repository.Employer = new EmployerResult { LogoFileName = fileName };
            _files.Add(JobPortalFilePaths.EmployerLogoFolder, fileName, [5]);

            var result = await Service().GetEmployerLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([5], file.Content);
        }

        [Fact]
        public async Task GetEmployerLogoAsync_NotAPoster_ReturnsForbidden()
        {
            var result = await Service().GetEmployerLogoAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
        }

        [Fact]
        public async Task GetEmployerLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.Employer = new EmployerResult();

            var result = await Service().GetEmployerLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.FileNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetEmployerLogoAsync_FileMissingOnDisk_ReturnsNotFound()
        {
            _repository.Employer = new EmployerResult { LogoFileName = "gone.png" };

            var result = await Service().GetEmployerLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task SaveEmployerAsync_Done_SanitisesTheAboutAndReturnsSuccess()
        {
            var input = new EmployerDTO { About = "<p>We serve <strong>everyone</strong>.</p><script>alert(1)</script>", Website = "   " };

            var result = await Service().SaveEmployerAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.DoesNotContain("script", _repository.Saved!.About, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<strong>everyone</strong>", _repository.Saved.About, StringComparison.Ordinal);
            Assert.Null(_repository.Saved.Website);
        }

        [Fact]
        public async Task SaveEmployerAsync_EmptyAbout_IsSavedAsNull()
        {
            await Service().SaveEmployerAsync(new EmployerDTO { About = "<p><br></p>", Website = " https://example.org " });

            Assert.Null(_repository.Saved!.About);
            Assert.Equal("https://example.org", _repository.Saved.Website);
        }

        [Fact]
        public async Task SaveEmployerAsync_NotAPoster_ReturnsForbidden()
        {
            _repository.Answer = new JobManageResult { Result = (int)JobManageStatus.NotPoster };

            var result = await Service().SaveEmployerAsync(new EmployerDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.PosterOnly, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveEmployerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveEmployerAsync(new EmployerDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveEmployerLogoAsync_Done_KeepsTheNewFileAndDeletesTheOld()
        {
            _files.Add(JobPortalFilePaths.EmployerLogoFolder, "old.png", [1]);
            _repository.Answer = new JobManageResult { Result = (int)JobManageStatus.Done, OldFileName = "old.png" };

            var result = await Service().SaveEmployerLogoAsync(new EmployerLogoDTO { File = Upload("Logo.JPG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            string newName = Assert.Single(_repository.LogoWrites)!;
            Assert.EndsWith(".jpg", newName, StringComparison.Ordinal);
            Assert.Equal([Path.Combine(JobPortalFilePaths.EmployerLogoFolder, "old.png")], _files.Deleted);
            Assert.Equal([Path.Combine(JobPortalFilePaths.EmployerLogoFolder, newName)], _files.Files.Keys);
        }

        [Fact]
        public async Task SaveEmployerLogoAsync_Refused_DeletesTheNewFile()
        {
            _repository.Answer = new JobManageResult { Result = (int)JobManageStatus.NotPoster };

            var result = await Service().SaveEmployerLogoAsync(new EmployerLogoDTO { File = Upload("logo.png") });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal([Path.Combine(JobPortalFilePaths.EmployerLogoFolder, Assert.Single(_repository.LogoWrites)!)], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveEmployerLogoAsync_RepositoryThrows_DeletesTheNewFileAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveEmployerLogoAsync(new EmployerLogoDTO { File = Upload("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal([Path.Combine(JobPortalFilePaths.EmployerLogoFolder, Assert.Single(_repository.LogoWrites)!)], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteEmployerLogoAsync_LogoRemoved_DeletesTheFile()
        {
            _files.Add(JobPortalFilePaths.EmployerLogoFolder, "old.png", [1]);
            _repository.Answer = new JobManageResult { Result = (int)JobManageStatus.Done, OldFileName = "old.png" };

            var result = await Service().DeleteEmployerLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.FileRemoved, result.StatusMessage);
            Assert.Null(Assert.Single(_repository.LogoWrites));
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteEmployerLogoAsync_NoLogo_ReturnsNotFoundAndDeletesNothing()
        {
            var result = await Service().DeleteEmployerLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.FileNotFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteEmployerLogoAsync_NotAPoster_ReturnsForbidden()
        {
            _repository.Answer = new JobManageResult { Result = (int)JobManageStatus.NotPoster };

            var result = await Service().DeleteEmployerLogoAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
        }
    }
}
