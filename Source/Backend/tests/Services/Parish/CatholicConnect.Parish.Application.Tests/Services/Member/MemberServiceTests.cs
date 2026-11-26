namespace CatholicConnect.Parish.Application.Tests.Services.Member
{
    /// <summary>
    /// Tests for <see cref="MemberService"/>: every outcome of the lists, the read, the options, the photo, the add, the update, the archive, the restore and
    /// the delete with its exact status code and message, the photo file life cycle (stored before the save, the previous file removed after a replacement,
    /// the new file removed after a refusal or failure), the unauthenticated refusal and the exception path.
    /// </summary>
    public class MemberServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeMemberRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private MemberService Service(UserContextData? user = null)
        {
            return new MemberService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<MemberService>.Instance);
        }

        private static MemberSaveResult Outcome(MemberSaveStatus status)
        {
            return new MemberSaveResult { Result = (int)status };
        }

        private static FormFile Photo(string name = "photo.png")
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", name);
        }

        [Fact]
        public async Task GetMemberListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<MemberBaseResult> { Items = [new MemberBaseResult { Id = 3, FullName = "Smith, Ann" }], TotalCount = 1 };
            var query = new MemberQueryDTO();

            var result = await Service().GetMemberListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMemberListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMemberListAsync(new MemberQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMemberListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMemberListAsync(new MemberQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetArchivedListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.ArchivedPage = new PagedResult<ArchivedMemberResult> { Items = [new ArchivedMemberResult { Id = 3 }], TotalCount = 1 };
            var query = new MemberQueryDTO();

            var result = await Service().GetArchivedListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.ArchivedPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMemberByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Member = new MemberDetailResult();

            var result = await Service().GetMemberByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Member, result.ResultData);
        }

        [Fact]
        public async Task GetMemberByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetMemberByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetPhotoAsync_MemberWithoutAPhoto_ReturnsNotFound()
        {
            var result = await Service().GetPhotoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_FileMissingOnDisk_ReturnsNotFound()
        {
            _repository.PhotoFileName = "gone.png";

            var result = await Service().GetPhotoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Theory]
        [InlineData("stored.png", "image/png")]
        [InlineData("stored.jpg", "image/jpeg")]
        public async Task GetPhotoAsync_StoredFile_ReturnsTheFileWithItsContentType(string fileName, string contentType)
        {
            _repository.PhotoFileName = fileName;
            _files.Files[$"{ParishFilePaths.MemberPhotoFolder}/{fileName}"] = [1, 2, 3];

            var result = await Service().GetPhotoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([1, 2, 3], file.Content);
        }

        [Fact]
        public async Task AddMemberAsync_WithoutAPhoto_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new MemberSaveResult { Result = 8 };
            var input = new MemberDTO { FirstName = "Ann" };

            var result = await Service().AddMemberAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(8, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(_repository.ReceivedPhotoFileName);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddMemberAsync_WithAPhoto_StoresItBeforeTheSaveUnderAServerChosenName()
        {
            _repository.Outcome = new MemberSaveResult { Result = 8 };

            var result = await Service().AddMemberAsync(new MemberDTO { Photo = Photo("My Photo.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            string stored = Assert.Single(_files.Files.Keys);
            Assert.StartsWith($"{ParishFilePaths.MemberPhotoFolder}/", stored, StringComparison.Ordinal);
            Assert.EndsWith(".png", stored, StringComparison.Ordinal);
            Assert.DoesNotContain("My Photo", stored, StringComparison.Ordinal);
            Assert.Equal(stored, $"{ParishFilePaths.MemberPhotoFolder}/{_repository.ReceivedPhotoFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddMemberAsync_Refused_RemovesTheStoredPhoto()
        {
            _repository.Outcome = Outcome(MemberSaveStatus.CodeExists);

            var result = await Service().AddMemberAsync(new MemberDTO { Photo = Photo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.MemberCodeExists, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Theory]
        [InlineData(MemberSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.MemberCodeExists)]
        [InlineData(MemberSaveStatus.LoginEmailExists, ErrorCodes.Conflict, ParishMessages.LoginEmailExists)]
        [InlineData(MemberSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberLookupInvalid)]
        [InlineData(MemberSaveStatus.PasswordRequired, ErrorCodes.UnprocessableEntity, ParishMessages.SignInDataRequired)]
        [InlineData(MemberSaveStatus.FamilyInactive, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInactive)]
        [InlineData(MemberSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.MemberCodeRequired)]
        [InlineData(MemberSaveStatus.FamilyInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInvalid)]
        [InlineData(MemberSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddMemberAsync_Refused_ReturnsTheStatusAndMessage(MemberSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddMemberAsync(new MemberDTO { FirstName = "Ann" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddMemberAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddMemberAsync(new MemberDTO { Photo = Photo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateMemberAsync_PhotoReplaced_RemovesThePreviousFile()
        {
            _repository.Outcome = new MemberSaveResult { Result = (int)MemberSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.Files[$"{ParishFilePaths.MemberPhotoFolder}/old.png"] = [9];

            var result = await Service().UpdateMemberAsync(new MemberUpdateDTO { Id = 8, Photo = Photo() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            string stored = Assert.Single(_files.Files.Keys);
            Assert.DoesNotContain("old.png", stored, StringComparison.Ordinal);
            Assert.Equal($"{ParishFilePaths.MemberPhotoFolder}/old.png", Assert.Single(_files.Deleted));
        }

        [Fact]
        public async Task UpdateMemberAsync_Refused_RemovesTheNewFileAndKeepsTheOldOne()
        {
            _repository.Outcome = Outcome(MemberSaveStatus.LoginEmailExists);
            _files.Files[$"{ParishFilePaths.MemberPhotoFolder}/old.png"] = [9];

            var result = await Service().UpdateMemberAsync(new MemberUpdateDTO { Id = 8, Photo = Photo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal($"{ParishFilePaths.MemberPhotoFolder}/old.png", Assert.Single(_files.Files.Keys));
        }

        [Fact]
        public async Task UpdateMemberAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UpdateMemberAsync(new MemberUpdateDTO { Id = 8, Photo = Photo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateMemberAsync_CleanupFails_StillReturnsSuccess()
        {
            _repository.Outcome = new MemberSaveResult { Result = (int)MemberSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UpdateMemberAsync(new MemberUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(MemberSaveStatus.Done, ErrorCodes.Success, ParishMessages.ArchivedSuccessfully)]
        [InlineData(MemberSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MemberSaveStatus.IsFamilyHead, ErrorCodes.Conflict, ParishMessages.MemberIsHead)]
        public async Task ArchiveMemberAsync_Outcome_ReturnsTheStatusAndMessage(MemberSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().ArchiveMemberAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(MemberSaveStatus.Done, ErrorCodes.Success, ParishMessages.RestoredSuccessfully)]
        [InlineData(MemberSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task RestoreMemberAsync_Outcome_ReturnsTheStatusAndMessage(MemberSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().RestoreMemberAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(MemberSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(MemberSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MemberSaveStatus.IsFamilyHead, ErrorCodes.Conflict, ParishMessages.MemberIsHead)]
        public async Task DeleteMemberAsync_Outcome_ReturnsTheStatusAndMessage(MemberSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteMemberAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteMemberAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetArchivedListAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetArchivedListAsync(new MemberQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetArchivedListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetArchivedListAsync(new MemberQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMemberByIdAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMemberByIdAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMemberByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMemberByIdAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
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
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMemberAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateMemberAsync(new MemberUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateMemberAsync(new MemberUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ArchiveMemberAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).ArchiveMemberAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ArchiveMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ArchiveMemberAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task RestoreMemberAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).RestoreMemberAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RestoreMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RestoreMemberAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddMemberAsync(new MemberDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMemberAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteMemberAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }
    }
}
