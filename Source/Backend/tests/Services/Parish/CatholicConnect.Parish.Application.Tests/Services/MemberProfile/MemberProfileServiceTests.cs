namespace CatholicConnect.Parish.Application.Tests.Services.MemberProfile
{
    /// <summary>
    /// Tests for <see cref="MemberProfileService"/> and <see cref="MemberProfileRepository"/>: every outcome of the profile read, the photo read, the photo
    /// upload, the contact save and the photo removal with its exact status code and message, the photo files kept, stored and removed on each outcome, the
    /// unauthenticated refusal, the exception path with its log entry, and the procedure, ActionId and context values the repository sends.
    /// </summary>
    public class MemberProfileServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeMemberProfileRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<MemberProfileService> _logger = new();

        /// <summary>Gets every outcome of the contact save with the status code and message the service gives it.</summary>
        public static TheoryData<MemberProfileSaveStatus, int, string> ContactOutcomes { get; } = new()
        {
            { MemberProfileSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { MemberProfileSaveStatus.NoMember, ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember },
            { MemberProfileSaveStatus.NotAllowed, ErrorCodes.Forbidden, ParishMessages.MemberContactUpdateNotAllowed }
        };

        /// <summary>Builds the service under test.</summary>
        /// <param name="user">The user context, or null for a signed-in user.</param>
        /// <returns>The service.</returns>
        private MemberProfileService Service(UserContextData? user = null)
        {
            return new MemberProfileService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Builds an uploaded PNG file.</summary>
        /// <param name="name">The client file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Photo(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", name);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The relative path of a file in the member photo folder, as the fake file handler keys it.</summary>
        /// <param name="fileName">The stored name.</param>
        /// <returns>The relative path.</returns>
        private static string PhotoPath(string fileName)
        {
            return $"{ParishFilePaths.MemberPhotoFolder}/{fileName}";
        }

        /// <summary>A user with another parish and user id, to prove the repository sends the context's values.</summary>
        /// <returns>The user context.</returns>
        private static UserContextData OtherUser()
        {
            return new UserContextData { UserId = 31, DioceseId = 2, ParishId = 44, RoleId = 10 };
        }

        /// <summary>Checks the procedure, command type, ActionId, parish and user of a repository call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="action">The expected ActionId.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, DefaultNumber action)
        {
            Assert.Equal(StoredProcedure.MemberProfileManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Authentication.UserId));
        }

        /// <summary>A linked account gets its profile.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOwnProfileAsync_Profile_ReturnsSuccessWithTheProfile()
        {
            var result = await Service().GetOwnProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        /// <summary>An account without a member gets NotFound with the Member Portal message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOwnProfileAsync_NoMember_ReturnsNotFoundWithTheMessage()
        {
            _repository.Profile = null;

            var result = await Service().GetOwnProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.MemberPortalNotAMember, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A request without a user is refused before any data is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOwnProfileAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOwnProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing read answers InternalServerError and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOwnProfileAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetOwnProfileAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.GetMemberProfileFailed], Logged(LogLevel.Error));
        }

        /// <summary>A stored photo is answered with the media type of its extension, whatever its case.</summary>
        /// <param name="storedName">The stored name.</param>
        /// <param name="contentType">The expected media type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("stored.png", ParishFilePaths.PngContentType)]
        [InlineData("STORED.PNG", ParishFilePaths.PngContentType)]
        [InlineData("stored.jpg", ParishFilePaths.JpegContentType)]
        [InlineData("stored.jpeg", ParishFilePaths.JpegContentType)]
        public async Task GetPhotoAsync_FileStored_ReturnsTheFileWithItsContentType(string storedName, string contentType)
        {
            _repository.PhotoFileName = storedName;
            _files.Files[PhotoPath(storedName)] = _png;

            var result = await Service().GetPhotoAsync(null);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        /// <summary>The member asked for is passed to the repository unchanged (null: the own photo).</summary>
        /// <param name="memberId">The member asked for.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData(5)]
        public async Task GetPhotoAsync_MemberAskedFor_IsPassedToTheRepository(int? memberId)
        {
            await Service().GetPhotoAsync(memberId);

            Assert.Equal(memberId, _repository.ReceivedMemberId);
            Assert.Equal(1, _repository.Calls);
        }

        /// <summary>A member without a photo (or not of the family) gets NotFound without a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPhotoAsync_NoPhoto_ReturnsNotFoundWithoutAWarning()
        {
            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is gone from the folder gets NotFound and a warning naming the file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPhotoAsync_FileMissingOnDisk_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.PhotoFileName = "gone.png";

            var result = await Service().GetPhotoAsync(null);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal([ParishLogMessages.MemberProfilePhotoMissing], Logged(LogLevel.Warning));
        }

        /// <summary>A request without a user is refused before any data is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing read answers InternalServerError and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.GetMemberProfilePhotoFailed], Logged(LogLevel.Error));
        }

        /// <summary>A first photo is stored under a server name with the lower-case extension and nothing is removed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_FirstPhoto_StoresTheFileUnderAServerNameAndReturnsSuccess()
        {
            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("My Face.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.NotNull(_repository.ReceivedPhotoFileName);
            Assert.EndsWith(".png", _repository.ReceivedPhotoFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("My Face", _repository.ReceivedPhotoFileName, StringComparison.Ordinal);
            Assert.Single(_files.Files, pair => pair.Key == PhotoPath(_repository.ReceivedPhotoFileName));
            Assert.Empty(_files.Deleted);
        }

        /// <summary>Replacing a photo removes the previous file and keeps the new one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_ReplacingAPhoto_RemovesThePreviousFile()
        {
            _repository.PhotoOutcome = new MemberProfileSaveResult { Result = (int)MemberProfileSaveStatus.Done, PreviousPhotoFileName = "old.jpg" };
            _files.Files[PhotoPath("old.jpg")] = _png;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([PhotoPath("old.jpg")], _files.Deleted);
            Assert.Equal(PhotoPath(_repository.ReceivedPhotoFileName!), Assert.Single(_files.Files).Key);
        }

        /// <summary>A save the procedure refuses answers its status and removes the file just stored, never the previous one.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MemberProfileSaveStatus.NotAllowed, ErrorCodes.Forbidden, ParishMessages.MemberContactUpdateNotAllowed)]
        [InlineData(MemberProfileSaveStatus.NoMember, ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember)]
        [InlineData((MemberProfileSaveStatus)(-99), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadPhotoAsync_Refused_ReturnsTheStatusAndRemovesTheNewFile(MemberProfileSaveStatus status, int code, string message)
        {
            _repository.PhotoOutcome = new MemberProfileSaveResult { Result = (int)status, PreviousPhotoFileName = "old.jpg" };
            _files.Files[PhotoPath("old.jpg")] = _png;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([PhotoPath(_repository.ReceivedPhotoFileName!)], _files.Deleted);
            Assert.Equal(PhotoPath("old.jpg"), Assert.Single(_files.Files).Key);
        }

        /// <summary>A form without a photo is refused before anything is written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_NoPhoto_ReturnsBadRequestWithoutWriting()
        {
            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.PhotoRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        /// <summary>A request without a user is refused before anything is written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        /// <summary>A failing save answers InternalServerError, is logged and removes the file just stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
            Assert.Equal([ParishLogMessages.UploadMemberProfilePhotoFailed], Logged(LogLevel.Error));
        }

        /// <summary>A file that cannot be stored answers InternalServerError without calling the procedure or removing anything.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_FileCannotBeStored_ReturnsInternalServerErrorWithoutSaving()
        {
            _files.SaveThrows = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A previous file that cannot be removed is logged as a warning and the answer stays Success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadPhotoAsync_CleanupFails_StillAnswersSuccessAndLogsAWarning()
        {
            _repository.PhotoOutcome = new MemberProfileSaveResult { Result = (int)MemberProfileSaveStatus.Done, PreviousPhotoFileName = "old.jpg" };
            _files.DeleteThrows = true;

            var result = await Service().UploadPhotoAsync(new ProfilePhotoDTO { Photo = Photo("photo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([ParishLogMessages.MemberPhotoCleanupFailed], Logged(LogLevel.Warning));
        }

        /// <summary>Each outcome of the contact save gives its status and message, and the form is passed on.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContactOutcomes))]
        public async Task UpdateOwnContactAsync_Outcome_ReturnsTheStatusAndMessage(MemberProfileSaveStatus status, int code, string message)
        {
            _repository.ContactOutcome = new MemberProfileSaveResult { Result = (int)status };
            var input = new MemberProfileContactDTO { Mobile = "5551234567", Email = "ann@example.org" };

            var result = await Service().UpdateOwnContactAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedContact);
        }

        /// <summary>An outcome the service does not know answers SaveFailed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOwnContactAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.ContactOutcome = new MemberProfileSaveResult { Result = -99 };

            var result = await Service().UpdateOwnContactAsync(new MemberProfileContactDTO { Mobile = "5551234567" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>A request without a user is refused before anything is written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOwnContactAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateOwnContactAsync(new MemberProfileContactDTO { Mobile = "5551234567" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing save answers InternalServerError and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOwnContactAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().UpdateOwnContactAsync(new MemberProfileContactDTO { Mobile = "5551234567" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.UpdateMemberContactFailed], Logged(LogLevel.Error));
        }

        /// <summary>Removing a photo clears the stored name, answers DeleteSuccess and removes the file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemovePhotoAsync_Removed_ReturnsSuccessAndRemovesTheFile()
        {
            _repository.PhotoOutcome = new MemberProfileSaveResult { Result = (int)MemberProfileSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.Files[PhotoPath("old.png")] = _png;

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Null(_repository.ReceivedPhotoFileName);
            Assert.Equal(1, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        /// <summary>A member without a photo gets NotFound and nothing is removed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemovePhotoAsync_NoPhoto_ReturnsNotFoundAndRemovesNothing()
        {
            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A removal the procedure refuses gives its status and message and removes nothing.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MemberProfileSaveStatus.NotAllowed, ErrorCodes.Forbidden, ParishMessages.MemberContactUpdateNotAllowed)]
        [InlineData(MemberProfileSaveStatus.NoMember, ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember)]
        [InlineData((MemberProfileSaveStatus)(-99), ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task RemovePhotoAsync_Refused_ReturnsTheStatusAndRemovesNothing(MemberProfileSaveStatus status, int code, string message)
        {
            _repository.PhotoOutcome = new MemberProfileSaveResult { Result = (int)status };

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A request without a user is refused before anything is written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemovePhotoAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).RemovePhotoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A failing removal answers InternalServerError, is logged and removes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemovePhotoAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().RemovePhotoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Deleted);
            Assert.Equal([ParishLogMessages.RemoveMemberProfilePhotoFailed], Logged(LogLevel.Error));
        }

        /// <summary>No method of the service takes the user, the parish or a stored file name: they come from the token and the server.</summary>
        [Fact]
        public void Contract_TakesNoUserParishOrFileNameFromTheRequest()
        {
            Assert.All(
                typeof(IMemberProfileService).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "userId" or "parishId" or "photoFileName" or "updatedBy"));
        }

        /// <summary>The repository takes the user context and no method takes a user or parish.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(MemberProfileRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IMemberProfileRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "userId" or "parishId" or "updatedBy"));
        }

        /// <summary>The profile read sends ActionId 1 with the context's parish and user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetOwnProfile_SendsActionOneAndTheContext()
        {
            var handler = new RecordingDapperHandler();

            await new MemberProfileRepository(handler, OtherUser()).GetOwnProfileAsync();

            AssertScope(Assert.Single(handler.Calls), DefaultNumber.One);
        }

        /// <summary>The contact save sends ActionId 2, the context and the mobile and e-mail.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_UpdateOwnContact_SendsActionTwoTheContextAndTheContact()
        {
            var handler = new RecordingDapperHandler();

            await new MemberProfileRepository(handler, OtherUser()).UpdateOwnContactAsync(new MemberProfileContactDTO { Mobile = "5551234567", Email = "ann@example.org" });

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Two);
            Assert.Equal("5551234567", call.Parameters.Get<string>(Params.Common.Mobile));
            Assert.Equal("ann@example.org", call.Parameters.Get<string>(Params.Common.Email));
        }

        /// <summary>The photo read sends ActionId 3, the context and the member asked for.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetPhotoFileName_SendsActionThreeTheContextAndTheMember()
        {
            var handler = new RecordingDapperHandler();

            await new MemberProfileRepository(handler, OtherUser()).GetPhotoFileNameAsync(9);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Three);
            Assert.Equal(9, call.Parameters.Get<int?>(Params.Common.MemberId));
        }

        /// <summary>The photo save sends ActionId 4, the context and the stored name (null to remove it).</summary>
        /// <param name="photoFileName">The stored name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("stored.png")]
        [InlineData(null)]
        public async Task Repository_SetOwnPhoto_SendsActionFourTheContextAndTheName(string? photoFileName)
        {
            var handler = new RecordingDapperHandler();

            await new MemberProfileRepository(handler, OtherUser()).SetOwnPhotoAsync(photoFileName);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Four);
            Assert.Equal(photoFileName, call.Parameters.Get<string?>(Params.Common.PhotoFileName));
        }
    }
}
