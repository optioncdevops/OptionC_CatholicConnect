namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="ParishReadingPlanService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the list passes through; the save maps
    /// add and change; the delete answers 200 or 404 and a missing identifier never reaches the repository.
    /// </summary>
    public class ParishReadingPlanServiceTests
    {
        private readonly FakeStaffContentRepository _repository = new();
        private readonly RecordingLogger<ParishReadingPlanService> _logger = new();

        /// <summary>Every method of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Save", "Delete"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ParishReadingPlanService Service(UserContextData? user = null)
        {
            return new ParishReadingPlanService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(ParishReadingPlanService service, string method)
        {
            return method switch
            {
                "Get" => service.GetParishReadingPlansAsync(new ParishReadingPlanQueryDTO()),
                "Save" => service.SaveParishReadingPlanAsync(new ParishReadingPlanDTO { Id = 1 }),
                _ => service.DeleteParishReadingPlanAsync(1)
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
            var result = await Service().GetParishReadingPlansAsync(new ParishReadingPlanQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<PagedResult<ParishReadingPlanListResult>>(result.ResultData).TotalCount);
        }

        /// <summary>An add answers 201 with the new value and the saved message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AnAdd_Answers201()
        {
            _repository.Outcome = 12;

            var result = await Service().SaveParishReadingPlanAsync(new ParishReadingPlanDTO { Id = 0 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        /// <summary>A change answers 200 with the updated message, or 404 when the row is gone.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AChange_Answers200Or404()
        {
            var changed = await Service().SaveParishReadingPlanAsync(new ParishReadingPlanDTO { Id = 3 });
            _repository.Outcome = 0;
            var gone = await Service().SaveParishReadingPlanAsync(new ParishReadingPlanDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, changed.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, changed.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.ParishReadingPlanNotFound, gone.StatusMessage);
        }

        /// <summary>One plan is returned with its passages, 404 when it is missing, and an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOne_ReturnsThePlan_Or404()
        {
            var found = await Service().GetParishReadingPlanAsync(4);
            _repository.PlanMissing = true;
            var gone = await Service().GetParishReadingPlanAsync(4);
            _repository.Calls.Clear();
            var none = await Service().GetParishReadingPlanAsync(0);
            var anonymous = await Service(TestUsers.Anonymous()).GetParishReadingPlanAsync(4);
            _repository.Throws = true;
            var failed = await Service().GetParishReadingPlanAsync(4);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Single(Assert.IsType<ParishReadingPlanDetailResult>(found.ResultData).Items);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.ParishReadingPlanNotFound, gone.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal([nameof(IParishReadingPlanRepository.GetParishReadingPlanAsync)], _repository.Calls);
        }

        /// <summary>A delete answers 200, or 404 when the row is gone; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_Answers200Or404_AndRefusesAMissingIdWithoutTheRepository()
        {
            var deleted = await Service().DeleteParishReadingPlanAsync(4);
            _repository.Outcome = 0;
            var gone = await Service().DeleteParishReadingPlanAsync(4);
            _repository.Calls.Clear();
            var none = await Service().DeleteParishReadingPlanAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.ParishReadingPlanNotFound, gone.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
