namespace CatholicConnect.Donor.Application.Tests.Services.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileService"/>: the signed-in user's profile, its save outcomes with their exact status and message, the photo
    /// store (named after the user of the token) and download, and the exception paths.
    /// </summary>
    public class ProfileServiceTests
    {
        private readonly FakeProfileRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private ProfileService Service()
        {
            return new ProfileService(_repository, _files, new UserContextData { UserId = 42, OrganizationId = 1104, RoleId = (int)DonorRole.Donor }, NullLogger<ProfileService>.Instance);
        }

        [Fact]
        public async Task GetAsync_Profile_ReturnsIt()
        {
            _repository.Profile = new DonorProfileResult { UserId = 42 };

            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(42, Assert.IsType<DonorProfileResult>(result.ResultData).UserId);
        }

        [Fact]
        public async Task GetAsync_DeletedAccount_ReturnsNotFound()
        {
            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DirectoryOutcome.LookupInvalid, ErrorCodes.UnprocessableEntity, DonorMessages.LookupInvalid)]
        [InlineData(DirectoryOutcome.AlreadyMember, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var input = new ProfileDTO { FirstName = "First", LastName = "Last", PhoneNumber = "5551234567", Gender = 3 };

            var result = await Service().UpdateAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        [Fact]
        public async Task UpdateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAsync(new ProfileDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadPhotoAsync_Saved_NamesTheFileAfterTheTokenUser()
        {
            _repository.PreviousFileName = "42_old.png";
            _files.Files[$"{DonorFilePaths.ProfilePhotoFolder}/42_old.png"] = [1];

            var result = await Service().UploadPhotoAsync(new ImageUploadDTO { File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Matches("^42_[0-9a-f]{32}\\.png$", _repository.SavedFileName);
            Assert.Equal([$"{DonorFilePaths.ProfilePhotoFolder}/42_old.png"], _files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_DeletedAccount_ReturnsNotFoundAndDeletesTheNewFile()
        {
            _repository.Outcome = (int)DirectoryOutcome.NotFound;

            var result = await Service().UploadPhotoAsync(new ImageUploadDTO { File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadPhotoAsync(new ImageUploadDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task UploadPhotoAsync_RepositoryThrows_ReturnsInternalServerErrorAndDeletesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadPhotoAsync(new ImageUploadDTO { File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task GetPhotoAsync_StoredFile_ReturnsItAsJpeg()
        {
            _files.Files[$"{DonorFilePaths.ProfilePhotoFolder}/42_a.jpeg"] = [1, 2];
            _repository.StoredFile = new StoredFileResult { FileName = "42_a.jpeg" };

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetPhotoAsync_NoPhoto_ReturnsNotFound()
        {
            _repository.StoredFile = new StoredFileResult();

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
