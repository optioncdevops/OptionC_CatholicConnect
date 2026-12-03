namespace CatholicConnect.Parish.Application.Tests.Services.Song
{
    /// <summary>
    /// Tests for <see cref="SongService"/>: the reads (found, not found, a non-positive id without a database call, the categories), the add with the new id, the
    /// inline category add (Created with the id, an existing name a conflict), the update and delete outcomes, every outcome of MapRefusal (a category not of
    /// the parish 422, a song in use 409), the unauthenticated refusal without a database call, the logged exception paths with their templates and the null
    /// inputs.
    /// </summary>
    public class SongServiceTests
    {
        private readonly FakeSongRepository _repository = new();
        private readonly RecordingLogger<SongService> _logger = new();

        /// <summary>Gets every outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipContentSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipContentSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.SongTitleExists },
            { WorshipContentSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.SongCategoryInvalid },
            { WorshipContentSaveStatus.InUse, ErrorCodes.Conflict, ParishMessages.SongInUse }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private SongService Service(UserContextData? user = null)
        {
            return new SongService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSongsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new SongQueryDTO { Search = "Am", CategoryId = 2 };

            var result = await Service().GetSongsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISongRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the song, or NotFound when it is not of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSongAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var song = _repository.Song;
            var found = await Service().GetSongAsync(3);
            _repository.Song = null;
            var missing = await Service().GetSongAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(song, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISongRepository.GetByIdAsync), nameof(ISongRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>The options read answers the categories of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Categories_ReturnsSuccessWithTheCategories()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Categories, result.ResultData);
            Assert.Equal([nameof(ISongRepository.GetCategoriesAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetAndDelete_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetSongAsync(id), await service.DeleteSongAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved song answers Created with the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddSongAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = 12 };
            var input = new SongDTO { CategoryId = 2, Title = "Amazing Grace" };

            var result = await Service().AddSongAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISongRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddSongAsync_Refused_ReturnsTheStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().AddSongAsync(new SongDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved category answers Created with the new category identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddCategoryAsync_Saved_ReturnsCreatedWithTheId()
        {
            var input = new SongCategoryDTO { Name = "Hymns" };

            var result = await Service().AddCategoryAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISongRepository.AddCategoryAsync)], _repository.Calls);
        }

        /// <summary>A category name that exists answers Conflict with "This Category Already Exists." and no identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddCategoryAsync_Exists_ReturnsConflict()
        {
            _repository.CategoryOutcome = new WorshipContentSaveResult { Result = (int)WorshipContentSaveStatus.Exists };

            var result = await Service().AddCategoryAsync(new SongCategoryDTO { Name = "Hymns" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.SongCategoryExists, result.StatusMessage);
            Assert.Equal("This Category Already Exists.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A category add refused for another reason answers the status and message of MapRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(WorshipContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(WorshipContentSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.SongCategoryInvalid)]
        [InlineData(WorshipContentSaveStatus.InUse, ErrorCodes.Conflict, ParishMessages.SongInUse)]
        public async Task AddCategoryAsync_OtherRefusal_ReturnsTheMappedStatus(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.CategoryOutcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().AddCategoryAsync(new SongCategoryDTO { Name = "Hymns" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A done update answers Success with "Updated successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateSongAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new SongUpdateDTO { Id = 3, CategoryId = 2, Title = "Amazing Grace" };

            var result = await Service().UpdateSongAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISongRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateSongAsync_Refused_ReturnsTheStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().UpdateSongAsync(new SongUpdateDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers Success with "Deleted successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteSongAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteSongAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISongRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal (a song in use is a conflict).</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteSongAsync_Refused_ReturnsTheStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().DeleteSongAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetSongsAsync(new SongQueryDTO()), await service.GetSongAsync(3), await service.GetOptionsAsync(), await service.AddSongAsync(new SongDTO()),
                await service.AddCategoryAsync(new SongCategoryDTO { Name = "Hymns" }), await service.UpdateSongAsync(new SongUpdateDTO { Id = 3 }), await service.DeleteSongAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetSongsAsync(new SongQueryDTO()), await service.GetSongAsync(3), await service.GetOptionsAsync(), await service.AddSongAsync(new SongDTO()),
                await service.AddCategoryAsync(new SongCategoryDTO { Name = "Hymns" }), await service.UpdateSongAsync(new SongUpdateDTO { Id = 3 }), await service.DeleteSongAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetSongsFailed, ParishLogMessages.GetSongsFailed, ParishLogMessages.GetSongsFailed, ParishLogMessages.SaveSongFailed,
                    ParishLogMessages.SaveSongFailed, ParishLogMessages.SaveSongFailed, ParishLogMessages.DeleteSongFailed
                ],
                Logged(LogLevel.Error));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSongsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddSongAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddCategoryAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateSongAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = SongService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(WorshipContentSaveStatus.Done)]
        [InlineData((WorshipContentSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(WorshipContentSaveStatus status)
        {
            var (statusCode, statusMessage) = SongService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("A Song With This Name Already Exists.", ParishMessages.SongTitleExists);
            Assert.Equal("This Category Already Exists.", ParishMessages.SongCategoryExists);
            Assert.Equal("The Selected Category Is Not Valid.", ParishMessages.SongCategoryInvalid);
            Assert.Equal("This Song Is Used By A Worship Schedule And Cannot Be Deleted.", ParishMessages.SongInUse);
        }
    }
}
