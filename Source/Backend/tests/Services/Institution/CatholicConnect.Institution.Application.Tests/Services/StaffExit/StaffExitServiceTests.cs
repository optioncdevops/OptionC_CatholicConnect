namespace CatholicConnect.Institution.Application.Tests.Services.StaffExit
{
    /// <summary>
    /// Tests for <see cref="StaffExitService"/> (Exit tab, IN5): the reads, every outcome of recording an exit (the Staff page rules of 666 included) with its status code and
    /// message, the update and the token guard.
    /// </summary>
    public class StaffExitServiceTests
    {
        private readonly FakeStaffExitRepository _repository = new();

        private StaffExitService Service(UserContextData? user = null)
        {
            return new StaffExitService(_repository, user ?? TestData.Token(14, 1), NullLogger<StaffExitService>.Instance);
        }

        private static StaffExitDTO Exit()
        {
            return new StaffExitDTO { StaffId = 12, ExitOn = new DateTime(2026, 6, 30), ExitReasonId = 1 };
        }

        [Fact]
        public async Task Reads_AnswerTheData()
        {
            var exit = await Service().GetAsync(12);
            var reasons = await Service().GetReasonsAsync();

            Assert.Same(_repository.Exit, exit.ResultData);
            Assert.Equal(2, Assert.IsType<List<StaffTrackingOptionResult>>(reasons.ResultData).Count);
        }

        [Fact]
        public async Task Get_OtherInstitution_AnswersNotFound()
        {
            _repository.Exit = null;

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetAsync(99)).StatusCode);
        }

        [Fact]
        public async Task Add_Created_AnswersTheIdentifier()
        {
            var result = await Service().AddAsync(Exit());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
        }

        [Theory]
        [InlineData((int)StaffExitOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)StaffExitOutcome.AdminOnly, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData((int)StaffExitOutcome.CongregationRow, ErrorCodes.Conflict, StaffMessages.CongregationRow)]
        [InlineData((int)StaffExitOutcome.ReasonInvalid, ErrorCodes.BadRequest, StaffTrackingMessages.ExitReasonInvalid)]
        [InlineData((int)StaffExitOutcome.DateInvalid, ErrorCodes.BadRequest, StaffTrackingMessages.ExitOnInvalid)]
        [InlineData((int)StaffExitOutcome.AlreadyLeft, ErrorCodes.Conflict, StaffTrackingMessages.AlreadyLeft)]
        [InlineData((int)StaffExitOutcome.LastAdmin, ErrorCodes.Conflict, StaffMessages.LastAdmin)]
        public async Task Add_Refusal_AnswersItsMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(Exit());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData((int)StaffExitOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)StaffExitOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)StaffExitOutcome.ReasonInvalid, ErrorCodes.BadRequest, StaffTrackingMessages.ExitReasonInvalid)]
        [InlineData((int)StaffExitOutcome.AdminOnly, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        public async Task Update_MapsTheOutcome(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new StaffExitUpdateDTO { Id = 5, ExitReasonId = 2 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DatabaseFailsOrNoToken()
        {
            _repository.Throws = true;

            var failed = await Service().AddAsync(Exit());
            var anonymous = await Service(new UserContextData()).AddAsync(Exit());

            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
        }
    }
}
