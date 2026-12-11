namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="ParishDailyReadingService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the list passes through; the save maps
    /// add and change; the delete answers 200 or 404 and a missing identifier never reaches the repository.
    /// </summary>
    public class ParishDailyReadingServiceTests
    {
        private readonly FakeStaffContentRepository _repository = new();
        private readonly RecordingLogger<ParishDailyReadingService> _logger = new();

        /// <summary>Every method of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Save", "Delete"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ParishDailyReadingService Service(UserContextData? user = null)
        {
            return new ParishDailyReadingService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(ParishDailyReadingService service, string method)
        {
            return method switch
            {
                "Get" => service.GetParishDailyReadingsAsync(new ParishDailyReadingQueryDTO()),
                "Save" => service.SaveParishDailyReadingAsync(new ParishDailyReadingDTO { Id = 1 }),
                _ => service.DeleteParishDailyReadingAsync(1)
            };
        }

        /// <summary>Every method answers UnAuthorized without a user and touches no data.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WithoutAUser_AnswersUnAuthorized(string method)
        {
            var result = await Call(Service(TestUsers.Anonymous()), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError and logs when the repository throws.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs(string method)
        {
            _repository.Throws = true;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The list returns the repository page with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_ReturnsThePage()
        {
            var result = await Service().GetParishDailyReadingsAsync(new ParishDailyReadingQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<PagedResult<ParishDailyReadingListResult>>(result.ResultData).TotalCount);
        }

        /// <summary>An add answers 201 with the new value and the saved message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AnAdd_Answers201()
        {
            _repository.Outcome = 12;

            var result = await Service().SaveParishDailyReadingAsync(new ParishDailyReadingDTO { Id = 0 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        /// <summary>A change answers 200 with the updated message, or 404 when the row is gone.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AChange_Answers200Or404()
        {
            var changed = await Service().SaveParishDailyReadingAsync(new ParishDailyReadingDTO { Id = 3 });
            _repository.Outcome = 0;
            var gone = await Service().SaveParishDailyReadingAsync(new ParishDailyReadingDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, changed.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, changed.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.ParishDailyReadingNotFound, gone.StatusMessage);
        }

        /// <summary>A save that would duplicate another row answers 409, on an add and on a change.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_ADuplicate_Answers409()
        {
            _repository.Outcome = -1;

            var added = await Service().SaveParishDailyReadingAsync(new ParishDailyReadingDTO { Id = 0 });
            var changed = await Service().SaveParishDailyReadingAsync(new ParishDailyReadingDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Conflict, added.StatusCode);
            Assert.Equal(ParishMessages.ParishDailyReadingExists, added.StatusMessage);
            Assert.Equal(ErrorCodes.Conflict, changed.StatusCode);
            Assert.Equal(ParishMessages.ParishDailyReadingExists, changed.StatusMessage);
        }

        /// <summary>A delete answers 200, or 404 when the row is gone; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_Answers200Or404_AndRefusesAMissingIdWithoutTheRepository()
        {
            var deleted = await Service().DeleteParishDailyReadingAsync(4);
            _repository.Outcome = 0;
            var gone = await Service().DeleteParishDailyReadingAsync(4);
            _repository.Calls.Clear();
            var none = await Service().DeleteParishDailyReadingAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.ParishDailyReadingNotFound, gone.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
