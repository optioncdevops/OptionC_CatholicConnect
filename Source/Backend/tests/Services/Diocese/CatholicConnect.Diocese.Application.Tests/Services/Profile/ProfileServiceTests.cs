namespace CatholicConnect.Diocese.Application.Tests.Services.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileService"/>: every outcome of the read, options, photo read, upload, contact save and photo removal with its exact status code and message, the photo
    /// stored under a server name in the folder of the pastor pages or of the staff page (by the role of the account) with the previous file removed, the unauthenticated refusal and the
    /// exception path.
    /// </summary>
    public class ProfileServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeProfileRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private ProfileService Service(UserContextData? user = null)
        {
            return new ProfileService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<ProfileService>.Instance);
        }

        private static FormFile Photo(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name);
        }

        private static ContactDTO Contact()
        {
            return new ContactDTO { Mobile = "(555) 123-4567", AddressLine1 = "1 Main St", City = "Springfield", CountryId = 1, StateId = 5, ZipCode = "12345", MailingSameAsAddress = true };
        }

        [Fact]
        public async Task GetProfileAsync_Found_ReturnsSuccessWithTheProfile()
        {
            _repository.Profile = new ProfileResult { UserId = 7, FirstName = "Ann", Email = "ann@example.org", RoleName = "Admin", DioceseName = "Diocese Of X" };

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        [Fact]
        public async Task GetProfileAsync_UserGone_ReturnsNotFound()
        {
            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetProfileAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetProfileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_Options_ReturnsSuccessWithTheOptions()
        {
            _repository.Options = new ProfileOptionsResult { Countries = [new ProfileCountryOptionResult { CountryId = 1, CountryName = "United States", HasStates = true }] };

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("a1.png", DioceseFilePaths.PngContentType)]
        [InlineData("a1.jpg", DioceseFilePaths.JpegContentType)]
        [InlineData("a1.jpeg", DioceseFilePaths.JpegContentType)]
        public async Task GetPhotoAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { PhotoFileName = storedName, RoleId = StaffLimits.StaffRoleId };
            _files.Files[$"{DioceseFilePaths.StaffPhotoFolder}/{storedName}"] = _png;

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Theory]
        [InlineData(PriestLimits.BishopRoleId)]
        [InlineData(PriestLimits.PastorRoleId)]
        [InlineData(PriestLimits.AssociatePastorRoleId)]
        [InlineData(PriestLimits.AssistantPastorRoleId)]
        public async Task GetPhotoAsync_PastorRole_ReadsFromThePastorPhotoFolder(int roleId)
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { PhotoFileName = "p1.png", RoleId = roleId };
            _files.Files[$"{DioceseFilePaths.PriestPhotoFolder}/p1.png"] = _png;

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_StaffOrAdminRole_DoesNotReadFromThePastorPhotoFolder()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { PhotoFileName = "p1.png", RoleId = 1 };
            _files.Files[$"{DioceseFilePaths.PriestPhotoFolder}/p1.png"] = _png;

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_NoPhoto_ReturnsNotFound()
        {
            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoAsync_RowWithoutAFile_ReturnsNotFound()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { PhotoFileName = "missing.png", RoleId = 1 };

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadPhotoAsync_AdminAccount_StoresUnderAServerNameInTheStaffFolderAndRecordsIt()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { RoleId = 1 };

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("My Face.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            string stored = Assert.Single(_files.Files.Keys);
            Assert.StartsWith($"{DioceseFilePaths.StaffPhotoFolder}/", stored, StringComparison.Ordinal);
            Assert.EndsWith(".png", stored, StringComparison.Ordinal);
            Assert.DoesNotContain("My Face", stored, StringComparison.Ordinal);
            Assert.Equal(stored, $"{DioceseFilePaths.StaffPhotoFolder}/{_repository.ReceivedPhotoFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_PastorAccount_StoresInThePastorPhotoFolder()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { RoleId = PriestLimits.PastorRoleId };

            await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.jpg") });

            string stored = Assert.Single(_files.Files.Keys);
            Assert.StartsWith($"{DioceseFilePaths.PriestPhotoFolder}/", stored, StringComparison.Ordinal);
            Assert.EndsWith(".jpg", stored, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UploadPhotoAsync_ReplacesAPhoto_RemovesThePreviousFileOfTheSameFolder()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { RoleId = PriestLimits.PastorRoleId, PhotoFileName = "old.png" };
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.png" };

            await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal([$"{DioceseFilePaths.PriestPhotoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_UserGone_ReturnsNotFoundAndStoresNothing()
        {
            _repository.PhotoFile = null;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_SaveSaysNotFound_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = (int)ProfileSaveStatus.NotFound };

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_UnexpectedOutcome_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = (int)ProfileSaveStatus.StateRequired };

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoImage_ReturnsBadRequest()
        {
            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoUser_ReturnsUnAuthorizedAndStoresNothing()
        {
            var result = await Service(TestUsers.Anonymous()).UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UploadPhotoAsync_CleanupOfThePreviousFileThrows_StillReturnsSuccess()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Image = Photo("a.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task UpdateContactAsync_Done_ReturnsSuccess()
        {
            var contact = Contact();

            var result = await Service().UpdateContactAsync(contact);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Same(contact, _repository.ReceivedContact);
        }

        [Fact]
        public async Task UpdateContactAsync_UserGone_ReturnsNotFound()
        {
            _repository.Outcome = new ProfileSaveResult { Result = (int)ProfileSaveStatus.NotFound };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(ProfileSaveStatus.CountryInvalid)]
        [InlineData(ProfileSaveStatus.MailingCountryInvalid)]
        public async Task UpdateContactAsync_CountryNotValid_ReturnsUnprocessableEntity(ProfileSaveStatus status)
        {
            _repository.Outcome = new ProfileSaveResult { Result = (int)status };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ProfileCountryInvalid, result.StatusMessage);
            Assert.Equal("The Selected Country Is Not Valid.", result.StatusMessage);
        }

        [Theory]
        [InlineData(ProfileSaveStatus.StateNotInCountry)]
        [InlineData(ProfileSaveStatus.MailingStateNotInCountry)]
        public async Task UpdateContactAsync_StateNotInTheCountry_ReturnsUnprocessableEntity(ProfileSaveStatus status)
        {
            _repository.Outcome = new ProfileSaveResult { Result = (int)status };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.StateNotInCountry, result.StatusMessage);
        }

        [Theory]
        [InlineData(ProfileSaveStatus.StateRequired)]
        [InlineData(ProfileSaveStatus.MailingStateRequired)]
        public async Task UpdateContactAsync_StateRequired_ReturnsUnprocessableEntity(ProfileSaveStatus status)
        {
            _repository.Outcome = new ProfileSaveResult { Result = (int)status };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.StateRequired, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateContactAsync_UnknownOutcome_ReturnsInternalServerErrorWithSaveFailed()
        {
            _repository.Outcome = new ProfileSaveResult { Result = 99 };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateContactAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateContactAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task RemovePhotoAsync_Done_ReturnsSuccessAndRemovesTheFileOfTheStaffFolder()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { RoleId = 1, PhotoFileName = "old.png" };
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.png" };

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Equal([$"{DioceseFilePaths.StaffPhotoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task RemovePhotoAsync_PastorAccount_RemovesTheFileOfThePastorFolder()
        {
            _repository.PhotoFile = new ProfilePhotoFileResult { RoleId = PriestLimits.BishopRoleId, PhotoFileName = "old.png" };
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.png" };

            await Service().RemovePhotoAsync();

            Assert.Equal([$"{DioceseFilePaths.PriestPhotoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task RemovePhotoAsync_NoPhoto_ReturnsNotFoundAndDeletesNothing()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = (int)ProfileSaveStatus.NotFound };

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task RemovePhotoAsync_UnexpectedOutcome_ReturnsInternalServerErrorWithDeleteFailed()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = (int)ProfileSaveStatus.CountryInvalid };

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task RemovePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).RemovePhotoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RemovePhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullBody_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateContactAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UploadPhotoAsync(null!));
        }

        [Fact]
        public void Messages_AreTitleCaseSentencesEndingWithAPeriod()
        {
            string[] messages = [DioceseMessages.ProfileCountryInvalid, DioceseMessages.ProfilePhotoTooLarge, DioceseMessages.ProfileMailingAddressLine1Required, DioceseMessages.ProfileMailingCityRequired, DioceseMessages.ProfileMailingStateRequired, DioceseMessages.ProfileMailingCountryRequired, DioceseMessages.ProfileMailingZipCodeRequired];

            foreach (string message in messages)
            {
                Assert.EndsWith(".", message);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(!char.IsLetter(word[0]) || char.IsUpper(word[0]), message));
            }
        }
    }
}
