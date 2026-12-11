namespace CatholicConnect.Parish.Application.Tests.Services.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileService"/>: every outcome of the read, options, photo read, upload, contact save and photo removal with its exact status
    /// code and message, the photo stored under a server name with the previous file removed, the unauthenticated refusal and the exception path.
    /// </summary>
    public class ProfileServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeProfileRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly CommunicationCenter.FakeCfrArcAlertsClient _arcAlerts = new();

        private ProfileService Service(UserContextData? user = null)
        {
            return new ProfileService(_repository, _files, user ?? TestUsers.SignedIn(), _arcAlerts, NullLogger<ProfileService>.Instance);
        }

        private static FormFile Photo(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", name);
        }

        private static ContactDTO Contact()
        {
            return new ContactDTO { Mobile = "5551234567", MailingAddressLine1 = "1 Main St", MailingCity = "Springfield", MailingCountryId = 1, MailingStateId = 5, MailingZipCode = "12345", IsPhysicalSameAsMailing = true };
        }

        [Fact]
        public async Task GetProfileAsync_Found_ReturnsSuccessWithTheProfile()
        {
            _repository.Profile = new ProfileResult { UserId = 7, FirstName = "Ann", Email = "ann@example.org", RoleName = "Staff" };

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
        public async Task GetOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            _repository.Options = new ProfileOptionsResult { Countries = [new ProfileCountryOptionResult { CountryId = 1, CountryName = "United States", HasStates = true }], States = [new ProfileStateOptionResult { StateId = 5, CountryId = 1, StateName = "Texas" }] };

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
        [InlineData("stored.png", "image/png")]
        [InlineData("stored.jpg", "image/jpeg")]
        public async Task GetPhotoAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.PhotoFileName = storedName;
            _files.Files[$"{ParishFilePaths.PhotoFolder}/{storedName}"] = _png;

            var result = await Service().GetPhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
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
            _repository.PhotoFileName = "missing.png";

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
        public async Task UploadPhotoAsync_FirstPhoto_StoresTheFileUnderAServerNameAndReturnsSuccess()
        {
            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("My Face.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.NotNull(_repository.ReceivedPhotoFileName);
            Assert.EndsWith(".png", _repository.ReceivedPhotoFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("My Face", _repository.ReceivedPhotoFileName, StringComparison.Ordinal);
            Assert.Single(_files.Files, pair => pair.Key == $"{ParishFilePaths.PhotoFolder}/{_repository.ReceivedPhotoFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_ReplacingAPhoto_RemovesThePreviousFile()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.jpg" };
            _files.Files[$"{ParishFilePaths.PhotoFolder}/old.jpg"] = _png;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([$"{ParishFilePaths.PhotoFolder}/old.jpg"], _files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_UserGone_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = (int)ProfileSaveStatus.NotFound };

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoPhoto_ReturnsBadRequestWithoutWriting()
        {
            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.PhotoRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.jpg" };
            _files.DeleteThrows = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task UpdateContactAsync_Saved_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = Contact();

            var result = await Service().UpdateContactAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedContact);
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
        [InlineData(ProfileSaveStatus.MailingCountryInvalid, "The Selected Country Is Not Valid.")]
        [InlineData(ProfileSaveStatus.PhysicalCountryInvalid, "The Selected Country Is Not Valid.")]
        [InlineData(ProfileSaveStatus.MailingStateNotInCountry, "The Selected State Does Not Belong To The Country.")]
        [InlineData(ProfileSaveStatus.PhysicalStateNotInCountry, "The Selected State Does Not Belong To The Country.")]
        [InlineData(ProfileSaveStatus.MailingStateRequired, "State Is Required For The Selected Country.")]
        [InlineData(ProfileSaveStatus.PhysicalStateRequired, "State Is Required For The Selected Country.")]
        public async Task UpdateContactAsync_CountryOrStateRefused_ReturnsUnprocessableEntityWithTheMessage(ProfileSaveStatus status, string message)
        {
            _repository.Outcome = new ProfileSaveResult { Result = (int)status };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateContactAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = new ProfileSaveResult { Result = -99 };

            var result = await Service().UpdateContactAsync(Contact());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateContactAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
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
        public async Task RemovePhotoAsync_Removed_ReturnsSuccessAndRemovesTheFile()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.png" };
            _files.Files[$"{ParishFilePaths.PhotoFolder}/old.png"] = _png;

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task RemovePhotoAsync_NoPhoto_ReturnsNotFoundAndRemovesNothing()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = (int)ProfileSaveStatus.NotFound };

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task RemovePhotoAsync_FileCannotBeRemoved_StillAnswersSuccess()
        {
            _repository.PhotoOutcome = new ProfilePhotoSaveResult { Result = 1, PreviousPhotoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task RemovePhotoAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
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
        }

        [Fact]
        public async Task UpdateMobileAsync_SendsTheCurrentEmailAndNumberSoArcAlertsFindsTheSamePerson()
        {
            _repository.Profile = new ProfileResult { UserId = 7, FirstName = "Ann", Email = "ann@example.org", Mobile = "(555) 000-1111", RoleName = "Member" };

            await Service().UpdateMobileAsync(new MobileDTO { Mobile = "(555) 123-4567" });

            Assert.Equal("ann@example.org", _arcAlerts.ReceivedContact?.Email);
            Assert.Equal("(555) 000-1111", _arcAlerts.ReceivedContact?.Phone);
            Assert.Equal("(555) 123-4567", _arcAlerts.ReceivedContact?.NewPhone);
        }
        [Fact]
        public async Task UpdateMobileAsync_ParishWithoutArcAlerts_SavesWithThePlainMessage()
        {
            var result = await Service().UpdateMobileAsync(new MobileDTO { Mobile = "(555) 123-4567" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("(555) 123-4567", _arcAlerts.ReceivedContact?.NewPhone);
            Assert.Null(_arcAlerts.ReceivedContact?.NewEmail);
        }

        [Fact]
        public async Task UpdateMobileAsync_ArcAlertsUpdated_SaysSo()
        {
            _arcAlerts.Save = new CfrArcAlertsCallResult { Succeeded = true, Data = new CfrArcAlertsResult { HasArcAlerts = true } };

            var result = await Service().UpdateMobileAsync(new MobileDTO { Mobile = "(555) 123-4567" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ContactSavedWithArcAlerts, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMobileAsync_ArcAlertsRefused_KeepsTheSaveAndGivesTheReason()
        {
            _arcAlerts.Save = new CfrArcAlertsCallResult { Succeeded = false, Message = "Not an Arc Alerts user.", Data = new CfrArcAlertsResult { HasArcAlerts = true } };

            var result = await Service().UpdateMobileAsync(new MobileDTO { Mobile = "(555) 123-4567" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ContactSavedArcAlertsFailed + "Not an Arc Alerts user.", result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMobileAsync_CfrUnreachable_KeepsTheSaveAndSaysArcAlertsWasNotUpdated()
        {
            _arcAlerts.Throws = true;

            var result = await Service().UpdateMobileAsync(new MobileDTO { Mobile = "(555) 123-4567" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ContactSavedArcAlertsFailed + ParishMessages.ArcAlertsUnavailable, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMobileAsync_UserGone_ReturnsNotFoundAndDoesNotCallArcAlerts()
        {
            _repository.Outcome = new ProfileSaveResult { Result = 0 };

            var result = await Service().UpdateMobileAsync(new MobileDTO { Mobile = "(555) 123-4567" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(_arcAlerts.ReceivedContact);
        }

        [Fact]
        public async Task ChangeEmailAsync_Changed_SendsTheNewEmailToArcAlerts()
        {
            _arcAlerts.Save = new CfrArcAlertsCallResult { Succeeded = true, Data = new CfrArcAlertsResult { HasArcAlerts = true } };

            var result = await Service().ChangeEmailAsync(new ChangeEmailDTO { Email = " new@example.org ", CurrentPassword = "x" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.EmailChanged + " " + ParishMessages.ArcAlertsAlsoUpdated, result.StatusMessage);
            Assert.Equal("new@example.org", _arcAlerts.ReceivedContact?.NewEmail);
        }

        [Fact]
        public async Task ChangeEmailAsync_WrongPassword_Returns422AndDoesNotCallArcAlerts()
        {
            _repository.Outcome = new ProfileSaveResult { Result = -1 };

            var result = await Service().ChangeEmailAsync(new ChangeEmailDTO { Email = "new@example.org", CurrentPassword = "x" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.CurrentPasswordIncorrect, result.StatusMessage);
            Assert.Null(_arcAlerts.ReceivedContact);
        }
    }
}
