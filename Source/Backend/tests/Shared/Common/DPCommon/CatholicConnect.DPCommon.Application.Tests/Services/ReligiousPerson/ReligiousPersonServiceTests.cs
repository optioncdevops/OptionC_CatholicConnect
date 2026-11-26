namespace CatholicConnect.DPCommon.Application.Tests.Services.ReligiousPerson
{
    /// <summary>
    /// Tests for <see cref="ReligiousPersonService"/>: every outcome of the list, the read, the options, the photo, the add, the update, the delete and the photo
    /// upload and removal with its exact status code and message, the type passed through, the photo file life cycle (stored before the save, the previous file
    /// removed after a replacement, removal or delete, the new file removed when the person is not found or the save fails), the unauthenticated refusal and the
    /// exception path.
    /// </summary>
    public class ReligiousPersonServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeReligiousPersonRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private ReligiousPersonService Service(UserContextData? user = null)
        {
            return new ReligiousPersonService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<ReligiousPersonService>.Instance);
        }

        private static ReligiousPersonSaveResult Outcome(ReligiousPersonSaveStatus status, string? previous = null)
        {
            return new ReligiousPersonSaveResult { Result = (int)status, PreviousPhotoFileName = previous };
        }

        private static ReligiousPersonPhotoDTO PhotoInput(string name = "photo.PNG")
        {
            return new ReligiousPersonPhotoDTO { Id = 4, Photo = new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", name) };
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessWithThePageAndPassesTheType()
        {
            _repository.Page = new PagedResult<ReligiousPersonBaseResult> { Items = [new ReligiousPersonBaseResult { Id = 3 }], TotalCount = 1 };
            var query = new ReligiousPersonQueryDTO();

            var result = await Service().GetListAsync(ReligiousPersonType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(ReligiousPersonType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetListAsync_Page_CarriesTheCongregationColumnUnchanged()
        {
            _repository.Page = new PagedResult<ReligiousPersonBaseResult>
            {
                Items = [new ReligiousPersonBaseResult { Id = 3, CongregationName = "Society of Jesus", CongregationAbbreviation = "SJ" }, new ReligiousPersonBaseResult { Id = 4 }],
                TotalCount = 2
            };

            var result = await Service().GetListAsync(ReligiousPersonType.Men, new ReligiousPersonQueryDTO());

            var page = Assert.IsType<PagedResult<ReligiousPersonBaseResult>>(result.ResultData);
            Assert.Equal("Society of Jesus", page.Items[0].CongregationName);
            Assert.Equal("SJ", page.Items[0].CongregationAbbreviation);
            Assert.Null(page.Items[1].CongregationName);
        }

        [Fact]
        public async Task GetListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetListAsync(ReligiousPersonType.Men, new ReligiousPersonQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(ReligiousPersonType.Men, new ReligiousPersonQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(ReligiousPersonType.Men, null!));
        }

        [Fact]
        public async Task GetByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Person = new ReligiousPersonDetailResult();

            var result = await Service().GetByIdAsync(ReligiousPersonType.Seminarian, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Person, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal(ReligiousPersonType.Seminarian, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task GetByIdPhotoAndDelete_IdentifierBelowOne_ReturnBadRequestWithoutReadingData(int id)
        {
            var read = await Service().GetByIdAsync(ReligiousPersonType.Men, id);
            var photo = await Service().GetPhotoAsync(ReligiousPersonType.Men, id);
            var deleted = await Service().DeleteAsync(ReligiousPersonType.Men, id);

            Assert.All([read, photo, deleted], result => Assert.Equal(ErrorCodes.BadRequest, result.StatusCode));
            Assert.All([read, photo, deleted], result => Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetByIdAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetByIdAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync(ReligiousPersonType.Women);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(ReligiousPersonType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync(ReligiousPersonType.Women);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync(ReligiousPersonType.Women);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_StoredPng_ReturnsThePngFile()
        {
            _repository.PhotoFileName = "a.png";
            _files.Files[$"{DPCommonFilePaths.PeoplePhotoFolder}/a.png"] = _png;

            var result = await Service().GetPhotoAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DPCommonFilePaths.PngContentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetPhotoAsync_StoredJpeg_ReturnsTheJpegContentType()
        {
            _repository.PhotoFileName = "a.jpg";
            _files.Files[$"{DPCommonFilePaths.PeoplePhotoFolder}/a.jpg"] = _png;

            var result = await Service().GetPhotoAsync(ReligiousPersonType.Men, 4);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DPCommonFilePaths.JpegContentType, file.ContentType);
        }

        [Fact]
        public async Task GetPhotoAsync_NoPhoto_ReturnsNotFound()
        {
            var result = await Service().GetPhotoAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoAsync_FileMissing_ReturnsNotFound()
        {
            _repository.PhotoFileName = "gone.png";

            var result = await Service().GetPhotoAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync(ReligiousPersonType.Men, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new ReligiousPersonSaveResult { Result = 41 };
            var input = new ReligiousPersonDTO();

            var result = await Service().AddAsync(ReligiousPersonType.Seminarian, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(ReligiousPersonType.Seminarian, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(ReligiousPersonSaveStatus.LoginEmailExists, ErrorCodes.Conflict, DPCommonMessages.LoginEmailExists)]
        [InlineData(ReligiousPersonSaveStatus.EmailExists, ErrorCodes.Conflict, DPCommonMessages.ReligiousEmailExists)]
        [InlineData(ReligiousPersonSaveStatus.BloodGroupRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.BloodGroupRequired)]
        [InlineData(ReligiousPersonSaveStatus.SignInDataRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.SignInDataRequired)]
        [InlineData(ReligiousPersonSaveStatus.GridInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.GridInvalid)]
        [InlineData(ReligiousPersonSaveStatus.CountryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.CountryInvalid)]
        [InlineData(ReligiousPersonSaveStatus.MailingStateRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.StateRequired)]
        [InlineData(ReligiousPersonSaveStatus.PhysicalStateRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.StateRequired)]
        [InlineData(ReligiousPersonSaveStatus.MailingStateNotInCountry, ErrorCodes.UnprocessableEntity, DPCommonMessages.StateNotInCountry)]
        [InlineData(ReligiousPersonSaveStatus.PhysicalStateNotInCountry, ErrorCodes.UnprocessableEntity, DPCommonMessages.StateNotInCountry)]
        [InlineData(ReligiousPersonSaveStatus.DesignationInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.DesignationInvalid)]
        [InlineData(ReligiousPersonSaveStatus.MissionParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousMissionParishInvalid)]
        [InlineData(ReligiousPersonSaveStatus.ParishRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousParishRequired)]
        [InlineData(ReligiousPersonSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousParishInvalid)]
        [InlineData(ReligiousPersonSaveStatus.TypeInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousTypeInvalid)]
        [InlineData(ReligiousPersonSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((ReligiousPersonSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refused_ReturnsTheMappedStatusAndMessage(ReligiousPersonSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddAsync(ReligiousPersonType.Men, new ReligiousPersonDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddAsync(ReligiousPersonType.Men, new ReligiousPersonDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddAsync(ReligiousPersonType.Men, new ReligiousPersonDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(ReligiousPersonType.Men, null!));
        }

        [Fact]
        public async Task UpdateAsync_Done_ReturnsUpdated()
        {
            var input = new ReligiousPersonUpdateDTO { Id = 4 };

            var result = await Service().UpdateAsync(ReligiousPersonType.Women, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(ReligiousPersonType.Women, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(ReligiousPersonSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ReligiousPersonSaveStatus.EmailExists, ErrorCodes.Conflict, DPCommonMessages.ReligiousEmailExists)]
        [InlineData(ReligiousPersonSaveStatus.SignInDataRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.SignInDataRequired)]
        [InlineData((ReligiousPersonSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAsync_Refused_ReturnsTheMappedStatusAndMessage(ReligiousPersonSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateAsync(ReligiousPersonType.Women, new ReligiousPersonUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateAsync(ReligiousPersonType.Women, new ReligiousPersonUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAsync(ReligiousPersonType.Women, new ReligiousPersonUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(ReligiousPersonType.Men, null!));
        }

        [Fact]
        public async Task UploadPhotoAsync_Done_StoresTheFileAndRemovesThePreviousOne()
        {
            _files.Files[$"{DPCommonFilePaths.PeoplePhotoFolder}/old.png"] = _png;
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.Done, "old.png");

            var result = await Service().UploadPhotoAsync(ReligiousPersonType.Men, PhotoInput());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.PhotoUploaded, result.StatusMessage);
            string stored = Assert.IsType<string>(_repository.ReceivedPhotoFileName);
            Assert.EndsWith(".png", stored, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey($"{DPCommonFilePaths.PeoplePhotoFolder}/{stored}"));
            Assert.Equal([$"{DPCommonFilePaths.PeoplePhotoFolder}/old.png"], _files.Deleted);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UploadPhotoAsync_PersonNotFound_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.NotFound);

            var result = await Service().UploadPhotoAsync(ReligiousPersonType.Men, PhotoInput());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadPhotoAsync(ReligiousPersonType.Men, PhotoInput());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_SaveThrows_ReturnsInternalServerErrorWithoutCallingTheRepository()
        {
            _files.SaveThrows = true;

            var result = await Service().UploadPhotoAsync(ReligiousPersonType.Men, PhotoInput());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_CleanupThrows_KeepsTheAnswer()
        {
            _files.DeleteThrows = true;
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.Done, "old.png");

            var result = await Service().UploadPhotoAsync(ReligiousPersonType.Men, PhotoInput());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoUser_ReturnsUnAuthorizedWithoutStoringAFile()
        {
            var result = await Service(TestUsers.Anonymous()).UploadPhotoAsync(ReligiousPersonType.Men, PhotoInput());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadPhotoAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UploadPhotoAsync(ReligiousPersonType.Men, null!));
        }

        [Fact]
        public async Task RemovePhotoAsync_Done_ReturnsRemovedAndRemovesTheFile()
        {
            _files.Files[$"{DPCommonFilePaths.PeoplePhotoFolder}/old.png"] = _png;
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.Done, "old.png");

            var result = await Service().RemovePhotoAsync(ReligiousPersonType.Women, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.PhotoRemoved, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(ReligiousPersonType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task RemovePhotoAsync_NoPhoto_ReturnsNotFoundWithoutRemovingAFile()
        {
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.NotFound);

            var result = await Service().RemovePhotoAsync(ReligiousPersonType.Women, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task RemovePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).RemovePhotoAsync(ReligiousPersonType.Women, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RemovePhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RemovePhotoAsync(ReligiousPersonType.Women, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_Done_ReturnsDeletedAndRemovesThePhoto()
        {
            _files.Files[$"{DPCommonFilePaths.PeoplePhotoFolder}/old.png"] = _png;
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.Done, "old.png");

            var result = await Service().DeleteAsync(ReligiousPersonType.Seminarian, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(ReligiousPersonType.Seminarian, _repository.ReceivedType);
        }

        [Fact]
        public async Task DeleteAsync_NoPhoto_ReturnsDeletedWithoutRemovingAFile()
        {
            var result = await Service().DeleteAsync(ReligiousPersonType.Seminarian, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteAsync_Missing_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(ReligiousPersonSaveStatus.NotFound);

            var result = await Service().DeleteAsync(ReligiousPersonType.Seminarian, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteAsync(ReligiousPersonType.Seminarian, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteAsync(ReligiousPersonType.Seminarian, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_Done_ReturnsTheFallback()
        {
            var (code, message) = ReligiousPersonService.MapRefusal(ReligiousPersonSaveStatus.Done, ErrorMessages.SaveFailed);

            Assert.Equal(ErrorCodes.InternalServerError, code);
            Assert.Equal(ErrorMessages.SaveFailed, message);
        }
    }
}
