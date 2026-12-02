namespace CatholicConnect.Parish.Application.Tests.Services.PastorMessage
{
    /// <summary>
    /// Tests for <see cref="PastorMessageService"/>: the read answers the saved message or, when the parish has saved none, an empty message without a change
    /// date with Success; the save answers "Saved successfully." (200, not 201: one row per parish) or the refusal MapRefusal gives (404 when the parish is gone,
    /// a failed save otherwise), the unauthenticated refusal without a database call, the logged exception paths with the context's parish and user, the null
    /// input, and the repository that sends the parish and the user of the context.
    /// </summary>
    public class PastorMessageServiceTests
    {
        private readonly FakePastorMessageRepository _repository = new();
        private readonly MessageLogger<PastorMessageService> _logger = new();

        /// <summary>Gets every refused outcome of the save with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<PastorMessageSaveStatus, int, string> Refusals { get; } = new()
        {
            { PastorMessageSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private PastorMessageService Service(UserContextData? user = null)
        {
            return new PastorMessageService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The read answers the saved message with its last change.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMessageAsync_Saved_ReturnsSuccessWithTheMessage()
        {
            var result = await Service().GetMessageAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Message, result.ResultData);
            Assert.Equal([nameof(IPastorMessageRepository.GetAsync)], _repository.Calls);
        }

        /// <summary>A parish without a saved message gets Success with an empty message and no change date, not NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMessageAsync_NoneSaved_ReturnsAnEmptyMessage()
        {
            _repository.Message = null;

            var result = await Service().GetMessageAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var message = Assert.IsType<PastorMessageResult>(result.ResultData);
            Assert.Equal(string.Empty, message.Message);
            Assert.Null(message.ChangedAt);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A done save answers Success (200) with "Saved successfully.", no data, and passes the message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveMessageAsync_Done_ReturnsSavedAndPassesTheMessage()
        {
            var input = new PastorMessageDTO { Message = "Peace be with you." };

            var result = await Service().SaveMessageAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IPastorMessageRepository.SaveAsync)], _repository.Calls);
        }

        /// <summary>A refused save answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveMessageAsync_Refused_ReturnsTheStatusAndMessage(PastorMessageSaveStatus status, int code, string message)
        {
            _repository.Outcome = new PastorMessageSaveResult { Result = (int)status };

            var result = await Service().SaveMessageAsync(new PastorMessageDTO { Message = "Text" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A save outcome that is neither Done nor a known refusal is a failed save.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(2)]
        [InlineData(-99)]
        public async Task SaveMessageAsync_UnknownOutcome_IsAFailedSave(int outcome)
        {
            _repository.Outcome = new PastorMessageSaveResult { Result = outcome };

            var result = await Service().SaveMessageAsync(new PastorMessageDTO { Message = "Text" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <param name="userId">The user of the context.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12, RoleId = 1 });

            ResultArgs[] results = [await service.GetMessageAsync(), await service.SaveMessageAsync(new PastorMessageDTO { Message = "Text" })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with the context's parish and user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetMessageAsync(), await service.SaveMessageAsync(new PastorMessageDTO { Message = "Text" })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal([ParishLogMessages.GetPastorMessageFailed, ParishLogMessages.SavePastorMessageFailed], _logger.Entries.Select(entry => entry.Template));
            Assert.Equal(["Error while reading the pastor message of parish 12", "Error while saving the pastor message of parish 12 by user 7"], _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Error, entry.Level));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The save refuses a null message, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveMessageAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveMessageAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(PastorMessageRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IPastorMessageRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The read sends the context's parish with ActionId 2 to Parish.usp_PastorMessage_Manage.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Get_SendsTheContextsParish()
        {
            var handler = new RecordingDapperHandler();

            await new PastorMessageRepository(handler, TestUsers.SignedIn()).GetAsync();

            var call = Assert.Single(handler.Calls);
            Assert.Equal(StoredProcedure.PastorMessageManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)DefaultNumber.Two, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(12, call.Parameters.Get<int>(Params.Common.ParishId));
        }

        /// <summary>The save sends the context's parish and the context's user as the updater with ActionId 1, and the message unchanged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Save_SendsTheContextsParishAndUser()
        {
            var handler = new RecordingDapperHandler();

            await new PastorMessageRepository(handler, TestUsers.SignedIn()).SaveAsync(new PastorMessageDTO { Message = "Peace be with you." });

            var call = Assert.Single(handler.Calls);
            Assert.Equal(StoredProcedure.PastorMessageManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)DefaultNumber.One, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(12, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.UpdatedBy));
            Assert.Equal("Peace be with you.", call.Parameters.Get<string>(Params.PastorMessage.Message));
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(PastorMessageSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = PastorMessageService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(PastorMessageSaveStatus.Done)]
        [InlineData((PastorMessageSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(PastorMessageSaveStatus status)
        {
            var (statusCode, statusMessage) = PastorMessageService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of PastorMessageSaveStatus is covered by the refusal rows or is Done, with the procedure's codes.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            PastorMessageSaveStatus[] covered = [.. Refusals.Select(row => (PastorMessageSaveStatus)row[0]), PastorMessageSaveStatus.Done];

            Assert.Equal(Enum.GetValues<PastorMessageSaveStatus>().Order(), covered.Order());
            Assert.Equal(0, (int)PastorMessageSaveStatus.NotFound);
            Assert.Equal(1, (int)PastorMessageSaveStatus.Done);
        }

        /// <summary>A save stores the rich text reduced to the allow-list (P67): the script and the event attribute are gone before the repository is called.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveMessageAsync_RichText_PassesTheSanitisedHtml()
        {
            var input = new PastorMessageDTO { Message = "<p onclick=\"steal()\">Mass at <strong>nine</strong><script>alert(1)</script></p>" };

            await Service().SaveMessageAsync(input);

            Assert.Equal("<p>Mass at <strong>nine</strong></p>", input.Message);
            Assert.Same(input, _repository.ReceivedArgument);
        }
    }
}
