namespace CatholicConnect.Institution.Application.Tests.Services.StaffRecognition
{
    /// <summary>
    /// Tests for <see cref="StaffRecognitionService"/> (Role History and Recognition tabs, IN5): the service record, the reads, every write outcome with its status code and
    /// message, and the token guard.
    /// </summary>
    public class StaffRecognitionServiceTests
    {
        private readonly FakeStaffRecognitionRepository _repository = new();

        private StaffRecognitionService Service(UserContextData? user = null)
        {
            return new StaffRecognitionService(_repository, user ?? TestData.Token(14, 2), NullLogger<StaffRecognitionService>.Instance);
        }

        [Fact]
        public async Task GetServiceRecord_AnswersTheRecord()
        {
            var result = await Service().GetServiceRecordAsync(12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.ServiceRecord, result.ResultData);
        }

        [Fact]
        public async Task GetServiceRecord_OtherInstitution_AnswersNotFound()
        {
            _repository.ServiceRecord = null;

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetServiceRecordAsync(99)).StatusCode);
        }

        [Fact]
        public async Task ListAndById_AnswerTheData()
        {
            var list = await Service().GetListAsync(new StaffRecognitionQueryDTO { StaffId = 12 });
            var one = await Service().GetByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Same(_repository.Award, one.ResultData);
        }

        [Fact]
        public async Task Add_Created_AnswersTheIdentifier()
        {
            var result = await Service().AddAsync(new StaffRecognitionDTO { StaffId = 12, Title = "Teacher Of The Year" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(3, result.ResultData);
        }

        [Fact]
        public async Task Add_MilestoneAwarded_AnswersConflict()
        {
            _repository.Outcome = (int)StaffTrackingOutcome.MilestoneAwarded;

            var result = await Service().AddAsync(new StaffRecognitionDTO { StaffId = 12, Title = "5 Years Of Service", MilestoneYears = 5 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(StaffTrackingMessages.MilestoneAwarded, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData((int)StaffTrackingOutcome.Done, ErrorCodes.Success)]
        [InlineData((int)StaffTrackingOutcome.NotFound, ErrorCodes.NotFound)]
        [InlineData((int)StaffTrackingOutcome.MilestoneAwarded, ErrorCodes.Conflict)]
        public async Task Update_MapsTheOutcome(int outcome, int code)
        {
            _repository.Outcome = outcome;

            Assert.Equal(code, (await Service().UpdateAsync(new StaffRecognitionUpdateDTO { Id = 3, Title = "Award" })).StatusCode);
        }

        [Fact]
        public async Task Delete_DoneOrNotFound()
        {
            _repository.Outcome = 1;
            var done = await Service().DeleteAsync(3);
            _repository.Outcome = 0;
            var missing = await Service().DeleteAsync(99);

            Assert.Equal(ErrorMessages.DeleteSuccess, done.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        [Fact]
        public async Task DatabaseFailsOrNoToken()
        {
            _repository.Throws = true;

            var failed = await Service().GetServiceRecordAsync(12);
            var anonymous = await Service(new UserContextData()).GetServiceRecordAsync(12);

            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
        }
    }
}
