namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishService"/>: every outcome of the list, read, options, users, logo, add, update and delete operations with its exact
    /// status code and message, the password passed to the database (only when a password was typed), the logo files and the exception path.
    /// </summary>
    public class ParishServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private readonly FakeParishRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly FakeLegacySyncService _sync = new();
        private readonly FakeCfrSyncQueueService _cfrQueue = new();

        private ParishService Service(UserContextData? user = null)
        {
            return new ParishService(_repository, _files, user ?? TestUsers.SignedIn(), _sync, _cfrQueue, NullLogger<ParishService>.Instance);
        }

        private static FormFile Logo(string name = "crest.png")
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "logo", name);
        }

        [Fact]
        public async Task GetParishListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<ParishListResult> { Items = [new ParishListResult { Id = 3 }], TotalCount = 1 };

            var result = await Service().GetParishListAsync(new ParishQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetParishListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishListAsync(new ParishQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishListAsync(new ParishQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Parish = new ParishResult { Id = 3 };

            var result = await Service().GetParishByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Parish, result.ResultData);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetParishByIdAsync_WithPastors_ReturnsTheParishPriestAndThePastorNames()
        {
            _repository.Parish = new ParishResult { Id = 3, PastorName = "John Priest", PastorNames = "Ann Pastor, Bob Pastor", ClergyCount = 2 };

            var result = await Service().GetParishByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var parish = Assert.IsType<ParishResult>(result.ResultData);
            Assert.Equal("John Priest", parish.PastorName);
            Assert.Equal("Ann Pastor, Bob Pastor", parish.PastorNames);
            Assert.Equal(2, parish.ClergyCount);
        }

        [Fact]
        public async Task GetParishByIdAsync_NotFound_ReturnsNotFoundWithNoRecordFound()
        {
            var result = await Service().GetParishByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetParishByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishOptionsAsync_Lists_ReturnsSuccessWithTheListsAndPassesTheDiocese()
        {
            _repository.Options = new ParishOptionsResult { Dioceses = [new ParishDioceseOptionResult { DioceseId = 2 }], Pastors = [new ParishPersonOptionResult { PersonId = 9 }] };

            var result = await Service().GetParishOptionsAsync(2);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(2, _repository.ReceivedDioceseId);
        }

        [Fact]
        public async Task GetParishOptionsAsync_NoDiocese_PassesNull()
        {
            await Service().GetParishOptionsAsync(null);

            Assert.Null(_repository.ReceivedDioceseId);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task GetParishOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishOptionsAsync(2);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishOptionsAsync(2);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetParishUsersAsync_Found_ReturnsSuccessWithThePage()
        {
            _repository.UserPage = new ParishUserPageResult { ParishName = "Test", DioceseName = "Diocese", Items = [new ParishUserResult { UserId = 4 }], TotalCount = 1 };
            var query = new ParishUserQueryDTO { Id = 3 };

            var result = await Service().GetParishUsersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.UserPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedUserQuery);
        }

        [Fact]
        public async Task GetParishUsersAsync_UnknownParish_ReturnsNotFound()
        {
            var result = await Service().GetParishUsersAsync(new ParishUserQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetParishUsersAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishUsersAsync(new ParishUserQueryDTO { Id = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishUsersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishUsersAsync(new ParishUserQueryDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishLogoAsync_PngLogo_ReturnsTheFileWithItsContentType()
        {
            _repository.LogoFileName = "abc.png";
            _files.Files["Parishes/Logos/abc.png"] = _png;

            var result = await Service().GetParishLogoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(_png, file.Content);
            Assert.Equal(UserFilePaths.PngContentType, file.ContentType);
        }

        [Fact]
        public async Task GetParishLogoAsync_JpegLogo_ReturnsImageJpeg()
        {
            _repository.LogoFileName = "abc.jpg";
            _files.Files["Parishes/Logos/abc.jpg"] = [0xFF, 0xD8, 0xFF];

            var result = await Service().GetParishLogoAsync(3);

            Assert.Equal(UserFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetParishLogoAsync_NoLogoName_ReturnsNotFound()
        {
            var result = await Service().GetParishLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishLogoAsync_FileMissingFromTheFolder_ReturnsNotFound()
        {
            _repository.LogoFileName = "gone.png";

            var result = await Service().GetParishLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishLogoAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishLogoAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddParishAsync_Saved_ReturnsCreatedWithTheNewIdAndPassesThePasswordToTheDatabase()
        {
            _repository.Outcome = new ParishSaveResult { Result = 12 };

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Equal("Str0ng!Pass", _repository.ReceivedPassword);
            Assert.Null(_repository.ReceivedLogoFileName);
        }

        [Fact]
        public async Task AddParishAsync_WithPastors_PassesTheParishPriestAndThePastorsToTheDatabase()
        {
            _repository.Outcome = new ParishSaveResult { Result = 12 };

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", PastorId = 9, PastorIds = [13, 14], AssociatePastorIds = [10] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.NotNull(_repository.ReceivedAddInput);
            Assert.Equal(9, _repository.ReceivedAddInput.PastorId);
            Assert.Equal([13, 14], _repository.ReceivedAddInput.PastorIds);
            Assert.Equal([10], _repository.ReceivedAddInput.AssociatePastorIds);
        }

        [Fact]
        public async Task AddParishAsync_PastorRefused_ReturnsUnprocessableEntityWithTheClergyMessage()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.InvalidClergy };

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", PastorIds = [13] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ParishClergyInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task AddParishAsync_WithLogo_StoresTheFileUnderAServerChosenName()
        {
            _repository.Outcome = new ParishSaveResult { Result = 12 };

            await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", Logo = Logo("My Crest.PNG") });

            string name = Assert.IsType<string>(_repository.ReceivedLogoFileName);
            Assert.EndsWith(".png", name, StringComparison.Ordinal);
            Assert.DoesNotContain("Crest", name, StringComparison.Ordinal);
            Assert.Equal(_png, _files.Files[$"{ParishFilePaths.LogoFolder}/{name}"]);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.Conflict, ParishAcutisMessages.ParishCodeExists)]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, ParishAcutisMessages.ParishEmailExists)]
        [InlineData(ParishSaveStatus.AdminEmailExists, ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists)]
        [InlineData(ParishSaveStatus.InvalidDiocese, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ParishDioceseInvalid)]
        [InlineData(ParishSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData(ParishSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData(ParishSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired)]
        [InlineData(ParishSaveStatus.InvalidClergy, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ParishClergyInvalid)]
        [InlineData(ParishSaveStatus.HasUsers, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddParishAsync_Refused_ReturnsTheRuleAndRemovesTheStoredLogo(ParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)status };

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddParishAsync_NoUser_ReturnsUnAuthorizedAndStoresNothing()
        {
            var result = await Service(TestUsers.Anonymous()).AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddParishAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheStoredLogo()
        {
            _repository.Throws = true;

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddParishAsync_FileStoreThrows_ReturnsInternalServerErrorWithoutCallingTheRepository()
        {
            _files.SaveThrows = true;

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddParishAsync_LogoCleanupFails_StillReportsTheRefusal()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.CodeExists };
            _files.DeleteThrows = true;

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task UpdateParishAsync_DoneWithLogo_ReturnsUpdatedSuccessfullyAndRemovesTheReplacedLogo()
        {
            _files.Files["Parishes/Logos/old.png"] = _png;
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done, PreviousLogoFileName = "old.png" };

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(["Parishes/Logos/old.png"], _files.Deleted);
            Assert.Single(_files.Files);
            Assert.NotNull(_repository.ReceivedLogoFileName);
        }

        [Fact]
        public async Task UpdateParishAsync_DoneWithoutLogoChange_RemovesNothing()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done };

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
            Assert.Null(_repository.ReceivedLogoFileName);
        }

        [Fact]
        public async Task UpdateParishAsync_Done_SendsNoAdministratorPasswordToTheDatabase()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done };

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
            Assert.Null(_repository.ReceivedPassword);
        }

        [Fact]
        public void UpdateParishInput_CarriesNoAdministratorAccount()
        {
            string[] names = [.. typeof(ParishUpdateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.StartsWith("Admin", StringComparison.Ordinal) || name.Contains("Password", StringComparison.Ordinal));
            Assert.Contains(nameof(ParishDTO.AdminEmail), typeof(ParishDTO).GetProperties().Select(property => property.Name));
        }

        [Theory]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.Conflict, ParishAcutisMessages.ParishCodeExists)]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, ParishAcutisMessages.ParishEmailExists)]
        [InlineData(ParishSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData(ParishSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData(ParishSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired)]
        [InlineData(ParishSaveStatus.AdminEmailExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ParishSaveStatus.HasMissionParishes, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateParishAsync_Refused_ReturnsTheRuleAndRemovesTheNewLogo(ParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)status, PreviousLogoFileName = "old.png" };

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.DoesNotContain("Parishes/Logos/old.png", _files.Deleted);
        }

        [Fact]
        public async Task UpdateParishAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateParishAsync(new ParishUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateParishAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewLogo()
        {
            _repository.Throws = true;

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateParishAsync_LogoCleanupFails_StillReportsTheUpdate()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done, PreviousLogoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteParishAsync_Done_ReturnsDeletedSuccessfullyAndRemovesTheLogo()
        {
            _files.Files["Parishes/Logos/old.png"] = _png;
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done, PreviousLogoFileName = "old.png" };

            var result = await Service().DeleteParishAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(["Parishes/Logos/old.png"], _files.Deleted);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishSaveStatus.HasMissionParishes, ErrorCodes.Conflict, ParishAcutisMessages.ParishHasMissionParishes)]
        [InlineData(ParishSaveStatus.HasClergy, ErrorCodes.Conflict, ParishAcutisMessages.ParishHasClergy)]
        [InlineData(ParishSaveStatus.HasUsers, ErrorCodes.Conflict, ParishAcutisMessages.ParishHasUsers)]
        [InlineData(ParishSaveStatus.HasRecords, ErrorCodes.Conflict, ParishAcutisMessages.ParishHasRecords)]
        [InlineData(ParishSaveStatus.HasInstitutions, ErrorCodes.Conflict, ParishAcutisMessages.ParishHasInstitutions)]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteParishAsync_Refused_ReturnsTheTruthAndRemovesNothing(ParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)status, PreviousLogoFileName = "old.png" };

            var result = await Service().DeleteParishAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteParishAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteParishAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteParishAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteParishAsync_LogoCleanupFails_StillReportsTheDelete()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done, PreviousLogoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteParishAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public void Messages_AreTitleCaseSentences()
        {
            string[] messages =
            [
                ParishAcutisMessages.ParishCodeExists, ParishAcutisMessages.ParishEmailExists, ParishAcutisMessages.ParishDioceseInvalid, ParishAcutisMessages.ParishClergyInvalid,
                ParishAcutisMessages.ParishHasMissionParishes, ParishAcutisMessages.ParishHasClergy, ParishAcutisMessages.ParishHasUsers, ParishAcutisMessages.ParishHasRecords,
                ParishAcutisMessages.ParishHasInstitutions
            ];

            foreach (string message in messages)
            {
                Assert.EndsWith(".", message, StringComparison.Ordinal);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(char.IsUpper(word[0]) || char.IsDigit(word[0]), $"'{word}' in '{message}'"));
            }
        }

        [Fact]
        public async Task AddParishAsync_Saved_CopiesTheNewParishToTheLegacySystem()
        {
            _repository.Outcome = new ParishSaveResult { Result = 42 };

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("QueueAsync:Parish:42", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task AddParishAsync_LegacyFailure_StillReturnsCreated()
        {
            _repository.Outcome = new ParishSaveResult { Result = 42 };
            _sync.Result = false;

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Fact]
        public async Task AddParishAsync_Refused_DoesNotCallTheLegacySystem()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.CodeExists };

            _ = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task UpdateParishAsync_Done_RetriesTheLegacyLink()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done };

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("QueueAsync:Parish:5", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task UpdateParishAsync_NotFound_DoesNotCallTheLegacySystem()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.NotFound };

            _ = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 5 });

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task DeleteParishAsync_Done_DeletesTheLegacyParishAndAFailureKeepsTheAnswer()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done };
            _sync.Result = false;

            var result = await Service().DeleteParishAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("QueueAsync:ParishDelete:5", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task DeleteParishAsync_InUse_DoesNotCallTheLegacySystem()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.HasMissionParishes };

            _ = await Service().DeleteParishAsync(5);

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task AddParishAsync_Saved_QueuesTheNewParishForTheCfrSync()
        {
            _repository.Outcome = new ParishSaveResult { Result = 42 };

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(42, Assert.Single(_cfrQueue.Queued));
        }

        [Fact]
        public async Task AddParishAsync_CfrQueueFailure_StillReturnsCreated()
        {
            _repository.Outcome = new ParishSaveResult { Result = 42 };
            _cfrQueue.Result = false;

            var result = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Fact]
        public async Task AddParishAsync_Refused_DoesNotQueueTheCfrSync()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.CodeExists };

            _ = await Service().AddParishAsync(new ParishDTO { Password = "Str0ng!Pass" });

            Assert.Empty(_cfrQueue.Queued);
        }

        [Fact]
        public async Task UpdateParishAsync_Done_QueuesTheParishForTheCfrSync()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done };

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(5, Assert.Single(_cfrQueue.Queued));
        }

        [Fact]
        public async Task UpdateParishAsync_NotFound_DoesNotQueueTheCfrSync()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.NotFound };

            _ = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 5 });

            Assert.Empty(_cfrQueue.Queued);
        }

        [Fact]
        public async Task DeleteParishAsync_Done_DoesNotQueueTheCfrSync()
        {
            _repository.Outcome = new ParishSaveResult { Result = (int)ParishSaveStatus.Done };

            var result = await Service().DeleteParishAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_cfrQueue.Queued);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetParishListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetParishUsersAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddParishAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateParishAsync(null!));
            Assert.Empty(_sync.Calls);
        }
    }
}
