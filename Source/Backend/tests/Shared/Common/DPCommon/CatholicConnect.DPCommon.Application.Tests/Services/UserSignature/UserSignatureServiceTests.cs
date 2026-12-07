namespace CatholicConnect.DPCommon.Application.Tests.Services.UserSignature
{
    /// <summary>
    /// Tests for <see cref="UserSignatureService"/> and the scope parameters of <see cref="UserSignatureRepository"/>: every outcome of the read, the upload and the
    /// removal with its exact status code and message, the Member refusal of the own scope, the account check of the diocese and parish scopes, the file life cycle
    /// (stored under Users/Signatures before the save, the previous file removed after a replacement or removal, the new file removed when the account is not found
    /// or the save fails), the missing file warning, the unauthenticated refusal and the exception path.
    /// </summary>
    public class UserSignatureServiceTests
    {
        /// <summary>A small PNG body.</summary>
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        /// <summary>The repository fake.</summary>
        private readonly FakeUserSignatureRepository _repository = new();

        /// <summary>The file handler fake.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The logger that keeps the entries.</summary>
        private readonly RecordingLogger<UserSignatureService> _logger = new();

        /// <summary>Creates the service under test.</summary>
        /// <param name="user">The signed-in user, or null for the default one.</param>
        /// <returns>The service.</returns>
        private UserSignatureService Service(UserContextData? user = null)
        {
            return new UserSignatureService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A signed-in parish Member (role 10).</summary>
        /// <returns>The user context.</returns>
        private static UserContextData Member()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = UserSignatureLimits.MemberRoleId };
        }

        /// <summary>An upload with a PNG image.</summary>
        /// <param name="name">The client file name.</param>
        /// <returns>The input.</returns>
        private static UserSignatureImageDTO Image(string name = "sign.PNG")
        {
            return new UserSignatureImageDTO { Image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name) };
        }

        /// <summary>The relative path of a stored signature file.</summary>
        /// <param name="name">The stored name.</param>
        /// <returns>The path under Users/Signatures.</returns>
        private static string Stored(string name)
        {
            return $"{DPCommonFilePaths.UserSignatureFolder}/{name}";
        }

        [Fact]
        public async Task GetSignatureAsync_OwnPng_ReturnsThePngFile()
        {
            _repository.FileRow = new UserSignatureFileResult { SignatureFileName = "a.png" };
            _files.Files[Stored("a.png")] = _png;

            var result = await Service().GetSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DPCommonFilePaths.PngContentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(UserSignatureScope.Own, _repository.ReceivedScope);
        }

        [Fact]
        public async Task GetSignatureAsync_DioceseJpeg_ReturnsTheJpegContentTypeAndPassesTheAccount()
        {
            _repository.FileRow = new UserSignatureFileResult { SignatureFileName = "a.jpg" };
            _files.Files[Stored("a.jpg")] = _png;

            var result = await Service().GetSignatureAsync(UserSignatureScope.Diocese, 30);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DPCommonFilePaths.JpegContentType, file.ContentType);
            Assert.Equal(UserSignatureScope.Diocese, _repository.ReceivedScope);
            Assert.Equal(30, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetSignatureAsync_AccountNotInScope_ReturnsNotFound()
        {
            var result = await Service().GetSignatureAsync(UserSignatureScope.Parish, 30);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSignatureAsync_NoSignature_ReturnsNotFoundWithoutReadingAFile()
        {
            _repository.FileRow = new UserSignatureFileResult();

            var result = await Service().GetSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_logger.Entries);
        }

        [Fact]
        public async Task GetSignatureAsync_FileMissing_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.FileRow = new UserSignatureFileResult { SignatureFileName = "gone.png" };

            var result = await Service().GetSignatureAsync(UserSignatureScope.Diocese, 30);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(DPCommonLogMessages.UserSignatureMissing, entry.Template);
        }

        [Fact]
        public async Task GetSignatureAsync_MemberOwn_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service(Member()).GetSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureNotForMembers, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSignatureAsync_MemberReadingParishAccount_IsNotRefusedAsMember()
        {
            _repository.FileRow = new UserSignatureFileResult { SignatureFileName = "a.png" };
            _files.Files[Stored("a.png")] = _png;

            var result = await Service(Member()).GetSignatureAsync(UserSignatureScope.Parish, 30);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(UserSignatureScope.Diocese, 0)]
        [InlineData(UserSignatureScope.Parish, -1)]
        public async Task GetSignatureAsync_ScopeWithoutAccount_ReturnsBadRequestWithoutReadingData(UserSignatureScope scope, int id)
        {
            var result = await Service().GetSignatureAsync(scope, id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureUserInvalid, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSignatureAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogsAnError()
        {
            _repository.Throws = true;

            var result = await Service().GetSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.Equal(DPCommonLogMessages.GetUserSignatureFailed, entry.Template);
        }

        [Fact]
        public async Task SaveSignatureAsync_Done_StoresTheFileAndRemovesThePreviousOne()
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.One, PreviousFileName = "old.png" };

            var result = await Service().SaveSignatureAsync(UserSignatureScope.Diocese, 30, Image());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureUploaded, result.StatusMessage);
            string stored = Assert.IsType<string>(_repository.ReceivedFileName);
            Assert.EndsWith(".png", stored, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey(Stored(stored)));
            Assert.Equal([Stored("old.png")], _files.Deleted);
            Assert.Equal(UserSignatureScope.Diocese, _repository.ReceivedScope);
            Assert.Equal(30, _repository.ReceivedId);
        }

        [Fact]
        public async Task SaveSignatureAsync_DoneWithoutPreviousFile_RemovesNothing()
        {
            var result = await Service().SaveSignatureAsync(UserSignatureScope.Own, 0, Image());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureUploaded, result.StatusMessage);
            Assert.Empty(_files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task SaveSignatureAsync_AccountNotFound_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.Zero };

            var result = await Service().SaveSignatureAsync(UserSignatureScope.Parish, 30, Image());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedFileName!)], _files.Deleted);
        }

        [Fact]
        public async Task SaveSignatureAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().SaveSignatureAsync(UserSignatureScope.Own, 0, Image());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == DPCommonLogMessages.SaveUserSignatureFailed);
        }

        [Fact]
        public async Task SaveSignatureAsync_SaveThrows_ReturnsInternalServerErrorWithoutCallingTheRepository()
        {
            _files.SaveThrows = true;

            var result = await Service().SaveSignatureAsync(UserSignatureScope.Own, 0, Image());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task SaveSignatureAsync_CleanupThrows_KeepsTheAnswerAndLogsAWarning()
        {
            _files.DeleteThrows = true;
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.One, PreviousFileName = "old.png" };

            var result = await Service().SaveSignatureAsync(UserSignatureScope.Own, 0, Image());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureUploaded, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Template == DPCommonLogMessages.UserSignatureCleanupFailed);
        }

        [Fact]
        public async Task SaveSignatureAsync_MemberOwn_ReturnsForbiddenWithoutStoringAFile()
        {
            var result = await Service(Member()).SaveSignatureAsync(UserSignatureScope.Own, 0, Image());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureNotForMembers, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSignatureAsync_NoImage_ReturnsBadRequestWithSignatureRequired()
        {
            var result = await Service().SaveSignatureAsync(UserSignatureScope.Own, 0, new UserSignatureImageDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSignatureAsync_EmptyImage_ReturnsBadRequestWithSignatureRequired()
        {
            var input = new UserSignatureImageDTO { Image = new FormFile(new MemoryStream(), 0, 0, "image", "sign.png") };

            var result = await Service().SaveSignatureAsync(UserSignatureScope.Diocese, 30, input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureRequired, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Theory]
        [InlineData(UserSignatureScope.Diocese, 0)]
        [InlineData(UserSignatureScope.Parish, -3)]
        public async Task SaveSignatureAsync_ScopeWithoutAccount_ReturnsBadRequestWithoutStoringAFile(UserSignatureScope scope, int id)
        {
            var result = await Service().SaveSignatureAsync(scope, id, Image());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureUserInvalid, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSignatureAsync_NoUser_ReturnsUnAuthorizedWithoutStoringAFile()
        {
            var result = await Service(TestUsers.Anonymous()).SaveSignatureAsync(UserSignatureScope.Own, 0, Image());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSignatureAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveSignatureAsync(UserSignatureScope.Own, 0, null!));
        }

        [Fact]
        public async Task DeleteSignatureAsync_Done_ReturnsRemovedAndRemovesTheFile()
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.One, PreviousFileName = "old.png" };

            var result = await Service().DeleteSignatureAsync(UserSignatureScope.Parish, 30);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureRemoved, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored("old.png")], _files.Deleted);
            Assert.Equal(UserSignatureScope.Parish, _repository.ReceivedScope);
            Assert.Equal(30, _repository.ReceivedId);
        }

        [Fact]
        public async Task DeleteSignatureAsync_NoSignature_ReturnsNotFoundWithoutRemovingAFile()
        {
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.One };

            var result = await Service().DeleteSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteSignatureAsync_AccountNotFound_ReturnsNotFound()
        {
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.Zero, PreviousFileName = "old.png" };

            var result = await Service().DeleteSignatureAsync(UserSignatureScope.Diocese, 30);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteSignatureAsync_CleanupThrows_KeepsTheAnswer()
        {
            _files.DeleteThrows = true;
            _repository.Outcome = new UserSignatureOutcomeResult { Result = (int)DefaultNumber.One, PreviousFileName = "old.png" };

            var result = await Service().DeleteSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureRemoved, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Template == DPCommonLogMessages.UserSignatureCleanupFailed);
        }

        [Fact]
        public async Task DeleteSignatureAsync_MemberOwn_ReturnsForbidden()
        {
            var result = await Service(Member()).DeleteSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureNotForMembers, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(UserSignatureScope.Diocese, 0)]
        [InlineData(UserSignatureScope.Parish, -1)]
        public async Task DeleteSignatureAsync_ScopeWithoutAccount_ReturnsBadRequest(UserSignatureScope scope, int id)
        {
            var result = await Service().DeleteSignatureAsync(scope, id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.SignatureUserInvalid, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteSignatureAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogsAnError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSignatureAsync(UserSignatureScope.Own, 0);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == DPCommonLogMessages.RemoveUserSignatureFailed);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task Repository_GetOwn_SendsTheSignedInUserWithoutDioceseOrParish()
        {
            var handler = new RecordingDapperHandler();

            await new UserSignatureRepository(handler, TestUsers.SignedIn()).GetFileNameAsync(UserSignatureScope.Own, 30);

            var call = Assert.Single(handler.Calls);
            Assert.Equal(StoredProcedure.UserSignatureManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)DefaultNumber.One, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.UserId));
            Assert.Null(call.Parameters.Get<int?>(Params.Common.DioceseId));
            Assert.Null(call.Parameters.Get<int?>(Params.Common.ParishId));
        }

        [Fact]
        public async Task Repository_SetDiocese_SendsTheAccountTheTokenDioceseTheNameAndTheUpdater()
        {
            var handler = new RecordingDapperHandler();

            await new UserSignatureRepository(handler, TestUsers.SignedIn()).SetFileNameAsync(UserSignatureScope.Diocese, 30, "a.png");

            var call = Assert.Single(handler.Calls);
            Assert.Equal((int)DefaultNumber.Two, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(30, call.Parameters.Get<int>(Params.Common.UserId));
            Assert.Equal(1, call.Parameters.Get<int?>(Params.Common.DioceseId));
            Assert.Null(call.Parameters.Get<int?>(Params.Common.ParishId));
            Assert.Equal("a.png", call.Parameters.Get<string>(Params.Common.FileName));
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.UpdatedBy));
        }

        [Fact]
        public async Task Repository_ClearParish_SendsTheAccountAndTheTokenParish()
        {
            var handler = new RecordingDapperHandler();

            await new UserSignatureRepository(handler, TestUsers.SignedIn()).ClearFileNameAsync(UserSignatureScope.Parish, 30);

            var call = Assert.Single(handler.Calls);
            Assert.Equal((int)DefaultNumber.Three, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(30, call.Parameters.Get<int>(Params.Common.UserId));
            Assert.Null(call.Parameters.Get<int?>(Params.Common.DioceseId));
            Assert.Equal(12, call.Parameters.Get<int?>(Params.Common.ParishId));
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.UpdatedBy));
        }
    }
}
