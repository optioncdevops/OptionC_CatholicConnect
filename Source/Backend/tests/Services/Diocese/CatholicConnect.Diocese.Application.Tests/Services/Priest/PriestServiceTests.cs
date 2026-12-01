namespace CatholicConnect.Diocese.Application.Tests.Services.Priest
{
    /// <summary>
    /// Tests for <see cref="PriestService"/> and <see cref="PriestStatusMap"/>: every outcome of the Pastors screens with its status code and message, the password handling,
    /// the experience text of the history, and the photo and signature files.
    /// </summary>
    public class PriestServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        private readonly FakePriestRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private PriestService Service(UserContextData? user = null)
        {
            return new PriestService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<PriestService>.Instance);
        }

        private static FormFile Image(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name);
        }

        [Fact]
        public async Task GetPriestListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetPriestListAsync(new PriestQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<PriestSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
        }

        [Fact]
        public async Task GetPriestListAsync_SignedIn_CarriesTheCongregationColumnUnchanged()
        {
            _repository.ListItems = [new PriestSummaryResult { Id = 5, CongregationName = "Society of Jesus", CongregationAbbreviation = "SJ" }, new PriestSummaryResult { Id = 6 }];

            var result = await Service().GetPriestListAsync(new PriestQueryDTO());

            var page = Assert.IsType<PagedResult<PriestSummaryResult>>(result.ResultData);
            Assert.Equal("Society of Jesus", page.Items[0].CongregationName);
            Assert.Equal("SJ", page.Items[0].CongregationAbbreviation);
            Assert.Null(page.Items[1].CongregationName);
        }

        [Fact]
        public async Task GetPriestListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetPriestListAsync(new PriestQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPriestListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPriestListAsync(new PriestQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetPriestByIdAsync_Found_ReturnsTheDetailWithTheExperienceOfEveryPosting()
        {
            _repository.Detail = new PriestDetailResult
            {
                Priest = new PriestResult { Id = 5 },
                History =
                [
                    new PriestHistoryResult { DateFrom = new DateTime(2020, 1, 15), DateTo = new DateTime(2022, 4, 16) },
                    new PriestHistoryResult { DateFrom = DateTime.UtcNow.AddDays(-1) }
                ]
            };

            var result = await Service().GetPriestByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var detail = Assert.IsType<PriestDetailResult>(result.ResultData);
            Assert.Equal("2 Years 3 Months 1 Day", detail.History[0].ExperienceText);
            Assert.Equal("1 Day", detail.History[1].ExperienceText);
        }

        [Fact]
        public async Task GetPriestByIdAsync_Found_KeepsTheParishPriestFlagsAsRead()
        {
            _repository.Detail = new PriestDetailResult
            {
                Priest = new PriestResult { Id = 5, IsParishPriest = true },
                History =
                [
                    new PriestHistoryResult { DateFrom = new DateTime(2020, 1, 15), DateTo = new DateTime(2022, 4, 16), IsParishPriest = false },
                    new PriestHistoryResult { DateFrom = new DateTime(2022, 4, 16), IsParishPriest = true }
                ]
            };

            var result = await Service().GetPriestByIdAsync(5);

            var detail = Assert.IsType<PriestDetailResult>(result.ResultData);
            Assert.True(detail.Priest.IsParishPriest);
            Assert.False(detail.History[0].IsParishPriest);
            Assert.True(detail.History[1].IsParishPriest);
        }

        [Fact]
        public async Task GetPriestByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetPriestByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetPriestByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetPriestByIdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetPriestByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPriestByIdAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPriestOptionsAsync_SignedIn_ReturnsTheLists()
        {
            var result = await Service().GetPriestOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PriestOptionsResult>(result.ResultData);
        }

        [Fact]
        public async Task GetPriestOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetPriestOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task GetPriestOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPriestOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task AddPriestAsync_PositiveResult_ReturnsCreatedWithTheNewId()
        {
            _repository.AddResult = 42;

            var result = await Service().AddPriestAsync(new PriestDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AddPriestAsync_ParishPriestFlag_IsPassedAsGiven(bool isParishPriest)
        {
            await Service().AddPriestAsync(new PriestDTO { RoleId = PriestLimits.PastorRoleId, ParishId = 7, IsParishPriest = isParishPriest });

            Assert.Equal(isParishPriest, _repository.LastAdded?.IsParishPriest);
        }

        [Fact]
        public void PriestDTO_ParishPriestFlag_DefaultsToTrue()
        {
            Assert.True(new PriestDTO().IsParishPriest);
        }

        [Fact]
        public async Task AddPriestAsync_WithSignInAccess_PassesThePassword()
        {
            await Service().AddPriestAsync(new PriestDTO { HasPortalAccess = true, Password = "Strong#Pass1" });

            Assert.Equal("Strong#Pass1", _repository.LastPassword);
        }

        [Fact]
        public async Task AddPriestAsync_WithoutSignInAccess_DoesNotPassAPassword()
        {
            await Service().AddPriestAsync(new PriestDTO { HasPortalAccess = false, Password = "Strong#Pass1" });

            Assert.Null(_repository.LastPassword);
        }

        [Theory]
        [InlineData(PriestSaveStatus.LoginEmailExists, ErrorCodes.Conflict, "Login Email Already Exists.")]
        [InlineData(PriestSaveStatus.ContactEmailExists, ErrorCodes.Conflict, "Contact Email Already Exists.")]
        [InlineData(PriestSaveStatus.BishopExists, ErrorCodes.Conflict, "A Bishop Already Exists In This Diocese.")]
        [InlineData(PriestSaveStatus.PasswordNeeded, ErrorCodes.UnprocessableEntity, "A Password Is Required For Sign-In Access.")]
        [InlineData(PriestSaveStatus.EmailMissing, ErrorCodes.UnprocessableEntity, "A Login Email Or A Contact Email Is Required.")]
        [InlineData(PriestSaveStatus.FormationInvalid, ErrorCodes.UnprocessableEntity, "A Formation Row Is Not Valid.")]
        [InlineData(PriestSaveStatus.EducationInvalid, ErrorCodes.UnprocessableEntity, "An Education Row Is Not Valid.")]
        [InlineData(PriestSaveStatus.StateCountryMismatch, ErrorCodes.UnprocessableEntity, "State Does Not Belong To The Selected Country.")]
        [InlineData(PriestSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, "Parish Or Cluster Is Not Valid.")]
        [InlineData(PriestSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, "Role Is Not Valid.")]
        public async Task AddPriestAsync_ANegativeCode_IsMappedToItsStatusAndMessage(PriestSaveStatus code, int statusCode, string message)
        {
            _repository.AddResult = (int)code;

            var result = await Service().AddPriestAsync(new PriestDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddPriestAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddPriestAsync(new PriestDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddPriestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AddPriestAsync(new PriestDTO())).StatusCode);
        }

        [Fact]
        public async Task UpdatePriestAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task UpdatePriestAsync_NotFound_ReturnsNotFound()
        {
            _repository.Status = PriestSaveStatus.NotFound;

            var result = await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdatePriestAsync_LoginEmailExists_ReturnsConflict()
        {
            _repository.Status = PriestSaveStatus.LoginEmailExists;

            var result = await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.PriestLoginEmailExists, result.StatusMessage);
        }

        [Fact]
        public async Task UpdatePriestAsync_EmptyPassword_KeepsTheCurrentOne()
        {
            await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5, HasPortalAccess = true, Password = string.Empty });

            Assert.Null(_repository.LastPassword);
        }

        [Fact]
        public async Task UpdatePriestAsync_NewPasswordWithAccess_PassesIt()
        {
            await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5, HasPortalAccess = true, Password = "Strong#Pass1" });

            Assert.Equal("Strong#Pass1", _repository.LastPassword);
        }

        [Fact]
        public async Task UpdatePriestAsync_PasswordWithoutAccess_IsNotPassed()
        {
            await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5, HasPortalAccess = false, Password = "Strong#Pass1" });

            Assert.Null(_repository.LastPassword);
        }

        [Fact]
        public async Task UpdatePriestAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdatePriestAsync(new PriestUpdateDTO())).StatusCode);
        }

        [Fact]
        public async Task UpdatePriestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdatePriestAsync(new PriestUpdateDTO { Id = 5 })).StatusCode);
        }

        [Fact]
        public async Task DeletePriestAsync_Done_ReturnsDeletedSuccessfully()
        {
            var result = await Service().DeletePriestAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeletePriestAsync_Referred_ReturnsConflictWithItsMessage()
        {
            _repository.Status = PriestSaveStatus.Referred;

            var result = await Service().DeletePriestAsync(5);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.PriestReferred, result.StatusMessage);
        }

        [Fact]
        public async Task DeletePriestAsync_NotFound_ReturnsNotFound()
        {
            _repository.Status = PriestSaveStatus.NotFound;

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeletePriestAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePriestAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeletePriestAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePriestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeletePriestAsync(5)).StatusCode);
        }

        [Fact]
        public void StatusMap_AnUnknownCode_IsAServerError()
        {
            var (statusCode, message) = PriestStatusMap.Describe((PriestSaveStatus)(-123), ErrorMessages.UpdatedSuccessfully);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, message);
        }

        [Theory]
        [InlineData("a1.png", "image/png")]
        [InlineData("a1.jpg", "image/jpeg")]
        [InlineData("a1.jpeg", "image/jpeg")]
        public async Task GetPhotoAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.FileNames = new PriestFileNamesResult { PhotoFileName = storedName };
            _files.Files[$"{DioceseFilePaths.PriestPhotoFolder}/{storedName}"] = _png;

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetPhotoAsync_NoPhoto_ReturnsNotFound()
        {
            _repository.FileNames = new PriestFileNamesResult();

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_PastorNotFound_ReturnsNotFound()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_RecordedFileMissingFromTheFolder_ReturnsNotFound()
        {
            _repository.FileNames = new PriestFileNamesResult { PhotoFileName = "gone.png" };

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetSignatureAsync_FileStored_ReturnsTheFileFromTheSignatureFolder()
        {
            _repository.FileNames = new PriestFileNamesResult { SignatureFileName = "s1.png" };
            _files.Files[$"{DioceseFilePaths.PriestSignatureFolder}/s1.png"] = _png;

            var result = await Service().GetSignatureAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("image/png", Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetSignatureAsync_NoSignature_ReturnsNotFound()
        {
            _repository.FileNames = new PriestFileNamesResult { PhotoFileName = "p.png" };

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetSignatureAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetSignatureAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetSignatureAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetSignatureAsync(5)).StatusCode);
        }

        [Fact]
        public async Task SavePhotoAsync_Saved_StoresTheFileUnderAServerNameAndRemovesTheReplacedOne()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1, PreviousFileName = "old.png" };
            _files.Files[$"{DioceseFilePaths.PriestPhotoFolder}/old.png"] = _png;

            var result = await Service().SavePhotoAsync(new PriestPhotoDTO { Id = 5, Image = Image("My Photo.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.NotNull(_repository.LastStoredName);
            Assert.EndsWith(".png", _repository.LastStoredName, StringComparison.Ordinal);
            Assert.DoesNotContain("Photo", _repository.LastStoredName, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey($"{DioceseFilePaths.PriestPhotoFolder}/{_repository.LastStoredName}"));
            Assert.Equal([$"{DioceseFilePaths.PriestPhotoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task SavePhotoAsync_PastorNotFound_RemovesTheNewFileAndReturnsNotFound()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 0 };

            var result = await Service().SavePhotoAsync(new PriestPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task SavePhotoAsync_NoImage_ReturnsBadRequest()
        {
            var result = await Service().SavePhotoAsync(new PriestPhotoDTO { Id = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task SavePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SavePhotoAsync(new PriestPhotoDTO { Id = 5, Image = Image("p.png") })).StatusCode);
        }

        [Fact]
        public async Task SavePhotoAsync_RepositoryThrows_RemovesTheNewFileAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SavePhotoAsync(new PriestPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SavePhotoAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1, PreviousFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().SavePhotoAsync(new PriestPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task SavePhotoAsync_FileStoreFails_ReturnsInternalServerError()
        {
            _files.SaveThrows = true;

            var result = await Service().SavePhotoAsync(new PriestPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSignatureAsync_Saved_StoresTheFileInTheSignatureFolder()
        {
            var result = await Service().SaveSignatureAsync(new PriestSignatureDTO { Id = 5, Image = Image("sign.jpg") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(_files.Files.ContainsKey($"{DioceseFilePaths.PriestSignatureFolder}/{_repository.LastStoredName}"));
            Assert.EndsWith(".jpg", _repository.LastStoredName, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveSignatureAsync_PastorNotFound_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 0 };

            var result = await Service().SaveSignatureAsync(new PriestSignatureDTO { Id = 5, Image = Image("sign.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveSignatureAsync_NoImage_ReturnsBadRequest()
        {
            Assert.Equal(ErrorCodes.BadRequest, (await Service().SaveSignatureAsync(new PriestSignatureDTO { Id = 5 })).StatusCode);
        }

        [Fact]
        public async Task SaveSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SaveSignatureAsync(new PriestSignatureDTO { Id = 5, Image = Image("s.png") })).StatusCode);
        }

        [Fact]
        public async Task SaveSignatureAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SaveSignatureAsync(new PriestSignatureDTO { Id = 5, Image = Image("s.png") })).StatusCode);
        }

        [Fact]
        public async Task SaveSignatureAsync_ReplacesAndRemovesTheOldFile()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1, PreviousFileName = "old-sign.png" };

            await Service().SaveSignatureAsync(new PriestSignatureDTO { Id = 5, Image = Image("sign.png") });

            Assert.Equal([$"{DioceseFilePaths.PriestSignatureFolder}/old-sign.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeletePhotoAsync_PhotoExists_ClearsItAndRemovesTheFile()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1, PreviousFileName = "p.png" };
            _files.Files[$"{DioceseFilePaths.PriestPhotoFolder}/p.png"] = _png;

            var result = await Service().DeletePhotoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeletePhotoAsync_NoPhoto_ReturnsNotFound()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1 };

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_PastorNotFound_ReturnsNotFound()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 0 };

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1, PreviousFileName = "p.png" };
            _files.DeleteThrows = true;

            Assert.Equal(ErrorCodes.Success, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeleteSignatureAsync_SignatureExists_ClearsItAndRemovesTheFile()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1, PreviousFileName = "s.png" };
            _files.Files[$"{DioceseFilePaths.PriestSignatureFolder}/s.png"] = _png;

            var result = await Service().DeleteSignatureAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteSignatureAsync_NoSignature_ReturnsNotFound()
        {
            _repository.FileOutcome = new PriestFileOutcomeResult { Result = 1 };

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteSignatureAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeleteSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteSignatureAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeleteSignatureAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteSignatureAsync(5)).StatusCode);
        }
    }
}
