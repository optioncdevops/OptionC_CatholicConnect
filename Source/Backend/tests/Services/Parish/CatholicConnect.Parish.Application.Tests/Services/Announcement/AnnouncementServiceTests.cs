namespace CatholicConnect.Parish.Application.Tests.Services.Announcement
{
    /// <summary>
    /// Tests for <see cref="AnnouncementService"/>: the list, the read (found, not visible, a non-positive id without a database call) and the audiences; the add
    /// with the new id, the update and the delete with their standard messages; every outcome of MapRefusal (a title that exists 409, not the author 403, an
    /// audience a parish may not address 422, not found 404, Done or an unknown outcome a failed save); the unauthenticated refusal without a database call;
    /// the logged exception paths with the context's parish, user and row; the null inputs; and the repository that sends the parish, the user and the role of
    /// the context on every action.
    /// </summary>
    public class AnnouncementServiceTests
    {
        private readonly FakeAnnouncementRepository _repository = new();
        private readonly MessageLogger<AnnouncementService> _logger = new();

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<AnnouncementSaveStatus, int, string> Refusals { get; } = new()
        {
            { AnnouncementSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.AnnouncementTitleExists },
            { AnnouncementSaveStatus.NotAuthor, ErrorCodes.Forbidden, ParishMessages.AnnouncementNotAuthor },
            { AnnouncementSaveStatus.AudienceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.AnnouncementAudienceInvalid },
            { AnnouncementSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private AnnouncementService Service(UserContextData? user = null)
        {
            return new AnnouncementService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static AnnouncementDTO Form()
        {
            return new AnnouncementDTO { Title = "Parish Feast", Content = "Join us.", DateFrom = new DateTime(2026, 11, 15), DateTo = new DateTime(2026, 11, 22), AudienceIds = [-1, 4] };
        }

        /// <summary>A valid edit form.</summary>
        /// <returns>The form.</returns>
        private static AnnouncementUpdateDTO UpdateForm()
        {
            return new AnnouncementUpdateDTO { Id = 3, Title = "Parish Feast", Content = "Moved to Monday.", DateFrom = new DateTime(2026, 11, 16), AudienceIds = [4, -1, 4] };
        }

        /// <summary>A user of another parish and role, to show the repository sends the context's values and not fixed ones.</summary>
        /// <returns>The user context.</returns>
        private static UserContextData OtherUser()
        {
            return new UserContextData { UserId = 31, DioceseId = 2, ParishId = 44, RoleId = 5 };
        }

        /// <summary>Asserts the procedure, the action and the parish, user and role of <see cref="OtherUser"/> of one recorded call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="action">The expected ActionId.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, DefaultNumber action)
        {
            Assert.Equal(StoredProcedure.AnnouncementManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Authentication.UserId));
            Assert.Equal(5, call.Parameters.Get<int>(Params.Common.RoleId));
            Assert.Contains(Params.Announcement.Audiences.TrimStart('@'), call.Parameters.ParameterNames);
        }

        #region Reads

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAnnouncementsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new AnnouncementQueryDTO { Search = "Pa", FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };

            var result = await Service().GetAnnouncementsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IAnnouncementRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the announcement, or NotFound when the caller may not see it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAnnouncementAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var announcement = _repository.Announcement;
            var found = await Service().GetAnnouncementAsync(3);
            _repository.Announcement = null;
            var missing = await Service().GetAnnouncementAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(announcement, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IAnnouncementRepository.GetByIdAsync), nameof(IAnnouncementRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>The options read answers the audiences a parish announcement may address.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Audiences_ReturnsSuccessWithTheAudiences()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Audiences, result.ResultData);
            Assert.Equal([nameof(IAnnouncementRepository.GetAudiencesAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task GetAndDelete_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetAnnouncementAsync(id), await service.DeleteAnnouncementAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        #endregion Reads

        #region Add

        /// <summary>A saved announcement answers Created with "Saved Successfully." and the new identifier, and passes the form.</summary>
        /// <param name="newId">The new identifier the procedure answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(1)]
        [InlineData(12)]
        public async Task AddAnnouncementAsync_Saved_ReturnsCreatedWithTheId(int newId)
        {
            _repository.Outcome = new AnnouncementSaveResult { Result = newId };
            var input = Form();

            var result = await Service().AddAnnouncementAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved Successfully.", result.StatusMessage);
            Assert.Equal(newId, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IAnnouncementRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier and without a log entry.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddAnnouncementAsync_Refused_ReturnsTheStatusAndMessage(AnnouncementSaveStatus status, int code, string message)
        {
            _repository.Outcome = new AnnouncementSaveResult { Result = (int)status };

            var result = await Service().AddAnnouncementAsync(Form());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>An add outcome that is neither an identifier nor a known refusal is a failed save.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAnnouncementAsync_UnknownOutcome_IsAFailedSave()
        {
            _repository.Outcome = new AnnouncementSaveResult { Result = -50 };

            var result = await Service().AddAnnouncementAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        #endregion Add

        #region Update and delete

        /// <summary>A done update answers Success with "Updated Successfully." and passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateAnnouncementAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = UpdateForm();

            var result = await Service().UpdateAnnouncementAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated Successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IAnnouncementRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal (neither the author nor the Pastor 403).</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateAnnouncementAsync_Refused_ReturnsTheStatusAndMessage(AnnouncementSaveStatus status, int code, string message)
        {
            _repository.Outcome = new AnnouncementSaveResult { Result = (int)status };

            var result = await Service().UpdateAnnouncementAsync(UpdateForm());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A done delete answers Success with "Deleted Successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteAnnouncementAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteAnnouncementAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted Successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IAnnouncementRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal (neither the author nor the Pastor 403).</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteAnnouncementAsync_Refused_ReturnsTheStatusAndMessage(AnnouncementSaveStatus status, int code, string message)
        {
            _repository.Outcome = new AnnouncementSaveResult { Result = (int)status };

            var result = await Service().DeleteAnnouncementAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>An update or delete outcome that is neither Done nor a known refusal is a failed save.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(2)]
        [InlineData(-50)]
        public async Task UpdateAndDelete_UnknownOutcome_AreFailedSaves(int outcome)
        {
            _repository.Outcome = new AnnouncementSaveResult { Result = outcome };
            var service = Service();

            ResultArgs[] results = [await service.UpdateAnnouncementAsync(UpdateForm()), await service.DeleteAnnouncementAsync(3)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage));
        }

        #endregion Update and delete

        #region Guards and failures

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <param name="userId">The user of the context.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12, RoleId = 1 });

            ResultArgs[] results =
            [
                await service.GetAnnouncementsAsync(new AnnouncementQueryDTO()), await service.GetAnnouncementAsync(3), await service.GetOptionsAsync(),
                await service.AddAnnouncementAsync(Form()), await service.UpdateAnnouncementAsync(UpdateForm()), await service.DeleteAnnouncementAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The unauthenticated refusal comes before the identifier guard: a non-positive id without a user is 401, not 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAndDelete_NoUserAndNonPositiveId_ReturnUnAuthorized()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetAnnouncementAsync(0), await service.DeleteAnnouncementAsync(0)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template and the context's values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetAnnouncementsAsync(new AnnouncementQueryDTO()), await service.GetAnnouncementAsync(3), await service.GetOptionsAsync(),
                await service.AddAnnouncementAsync(Form()), await service.UpdateAnnouncementAsync(UpdateForm()), await service.DeleteAnnouncementAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetAnnouncementsFailed, ParishLogMessages.GetAnnouncementsFailed, ParishLogMessages.GetAnnouncementsFailed,
                    ParishLogMessages.SaveAnnouncementFailed, ParishLogMessages.SaveAnnouncementFailed, ParishLogMessages.DeleteAnnouncementFailed
                ],
                _logger.Entries.Select(entry => entry.Template));
            Assert.Equal(
                [
                    "Error while reading the announcements of parish 12", "Error while reading the announcements of parish 12",
                    "Error while reading the announcements of parish 12", "Error while saving an announcement of parish 12 by user 7",
                    "Error while saving an announcement of parish 12 by user 7", "Error while deleting announcement 3 by user 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Error, entry.Level));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAnnouncementsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAnnouncementAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAnnouncementAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        #endregion Guards and failures

        #region MapRefusal

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(AnnouncementSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = AnnouncementService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(AnnouncementSaveStatus.Done)]
        [InlineData((AnnouncementSaveStatus)(-50))]
        [InlineData((AnnouncementSaveStatus)2)]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(AnnouncementSaveStatus status)
        {
            var (statusCode, statusMessage) = AnnouncementService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of AnnouncementSaveStatus is covered by the refusal rows or is Done, with the procedure's codes.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            AnnouncementSaveStatus[] covered = [.. Refusals.Select(row => (AnnouncementSaveStatus)row[0]), AnnouncementSaveStatus.Done];

            Assert.Equal(Enum.GetValues<AnnouncementSaveStatus>().Order(), covered.Order());
            Assert.Equal([-99, -7, -5, 0, 1], Enum.GetValues<AnnouncementSaveStatus>().Select(status => (int)status).Order());
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("Announcement Title Already Exists.", ParishMessages.AnnouncementTitleExists);
            Assert.Equal("Only The Author Or The Pastor Can Change Or Delete This Announcement.", ParishMessages.AnnouncementNotAuthor);
            Assert.Equal("A Selected Audience Is Not Valid.", ParishMessages.AnnouncementAudienceInvalid);
        }

        #endregion MapRefusal

        #region Repository

        /// <summary>The repository takes the user, the parish and the role from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserParishAndRoleFromTheContext()
        {
            Assert.Contains(typeof(AnnouncementRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IAnnouncementRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The list sends the context's parish, user and role with ActionId 5, the range and the paging values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetList_SendsTheContextAndTheQuery()
        {
            var handler = new RecordingDapperHandler();
            var query = new AnnouncementQueryDTO { PageNumber = 2, PageSize = 25, Search = "Pa", SortBy = "title", SortDescending = true, FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };

            await new AnnouncementRepository(handler, OtherUser()).GetListAsync(query);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Five);
            Assert.Equal(new DateTime(2026, 11, 1), call.Parameters.Get<DateTime?>(Params.Announcement.FromDate));
            Assert.Equal(new DateTime(2026, 11, 30), call.Parameters.Get<DateTime?>(Params.Announcement.ToDate));
            Assert.Equal(2, call.Parameters.Get<int>(Params.Common.PageNumber));
            Assert.Equal(25, call.Parameters.Get<int>(Params.Common.PageSize));
            Assert.Equal("Pa", call.Parameters.Get<string>(Params.Common.Search));
            Assert.Equal("title", call.Parameters.Get<string>(Params.Common.SortBy));
            Assert.True(call.Parameters.Get<bool>(Params.Common.SortDescending));
        }

        /// <summary>The read sends the context's parish, user and role with ActionId 4 and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetById_SendsTheContextAndTheId()
        {
            var handler = new RecordingDapperHandler();

            await new AnnouncementRepository(handler, OtherUser()).GetByIdAsync(3);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Four);
            Assert.Equal(3, call.Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The audiences read sends the context's parish, user and role with ActionId 6.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetAudiences_SendsTheContext()
        {
            var handler = new RecordingDapperHandler();

            var audiences = await new AnnouncementRepository(handler, OtherUser()).GetAudiencesAsync();

            AssertScope(Assert.Single(handler.Calls), DefaultNumber.Six);
            Assert.Empty(audiences);
        }

        /// <summary>The add sends the context's parish, user (the author) and role with ActionId 1 and the form's columns.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Add_SendsTheContextAndTheForm()
        {
            var handler = new RecordingDapperHandler();

            await new AnnouncementRepository(handler, OtherUser()).AddAsync(Form());

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.One);
            Assert.Equal("Parish Feast", call.Parameters.Get<string>(Params.Announcement.Title));
            Assert.Equal("Join us.", call.Parameters.Get<string>(Params.Announcement.Content));
            Assert.Equal(new DateTime(2026, 11, 15), call.Parameters.Get<DateTime?>(Params.Announcement.DateFrom));
            Assert.Equal(new DateTime(2026, 11, 22), call.Parameters.Get<DateTime?>(Params.Announcement.DateTo));
            Assert.DoesNotContain(Params.Common.Id.TrimStart('@'), call.Parameters.ParameterNames);
        }

        /// <summary>The update sends the context's parish, user and role with ActionId 2, the identifier and the form's columns.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Update_SendsTheContextTheIdAndTheForm()
        {
            var handler = new RecordingDapperHandler();

            await new AnnouncementRepository(handler, OtherUser()).UpdateAsync(UpdateForm());

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Two);
            Assert.Equal(3, call.Parameters.Get<int>(Params.Common.Id));
            Assert.Equal("Moved to Monday.", call.Parameters.Get<string>(Params.Announcement.Content));
            Assert.Null(call.Parameters.Get<DateTime?>(Params.Announcement.DateTo));
        }

        /// <summary>The delete sends the context's parish, user and role with ActionId 3 and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Delete_SendsTheContextAndTheId()
        {
            var handler = new RecordingDapperHandler();

            await new AnnouncementRepository(handler, OtherUser()).DeleteAsync(3);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Three);
            Assert.Equal(3, call.Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The audience table holds each audience once, in the column of dbo.AnnouncementAudienceType, and is empty for no audience.</summary>
        [Fact]
        public void Repository_AudienceTable_HoldsEachAudienceOnce()
        {
            using var table = AnnouncementRepository.ToAudienceTable([4, -1, 4]);
            using var empty = AnnouncementRepository.ToAudienceTable([]);

            Assert.Equal(nameof(AnnouncementBaseDTO.AudienceIds), Assert.Single(table.Columns.Cast<DataColumn>()).ColumnName);
            Assert.Equal([4, -1], table.Rows.Cast<DataRow>().Select(row => (int)row[0]));
            Assert.Empty(empty.Rows);
        }

        #endregion Repository

        /// <summary>An add stores the rich text reduced to the allow-list (P67): the script and the event attribute are gone before the repository is called.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAnnouncementAsync_RichText_PassesTheSanitisedHtml()
        {
            var input = Form();
            input.Content = "<p onclick=\"steal()\">Mass at <strong>nine</strong><script>alert(1)</script></p>";

            await Service().AddAnnouncementAsync(input);

            Assert.Equal("<p>Mass at <strong>nine</strong></p>", input.Content);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>An update stores the rich text reduced to the allow-list (P67).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateAnnouncementAsync_RichText_PassesTheSanitisedHtml()
        {
            var input = UpdateForm();
            input.Content = "<p onclick=\"steal()\">Mass at <strong>nine</strong><script>alert(1)</script></p>";

            await Service().UpdateAnnouncementAsync(input);

            Assert.Equal("<p>Mass at <strong>nine</strong></p>", input.Content);
            Assert.Same(input, _repository.ReceivedArgument);
        }
    }
}
