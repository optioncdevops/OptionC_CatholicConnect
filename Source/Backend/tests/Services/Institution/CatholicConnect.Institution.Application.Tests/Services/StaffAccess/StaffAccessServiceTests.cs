namespace CatholicConnect.Institution.Application.Tests.Services.StaffAccess
{
    /// <summary>
    /// Tests for <see cref="StaffAccessService"/> (IN9): Admin only, every outcome of Institution.usp_StaffAccess_Manage with its status and message, the exception path.
    /// </summary>
    public class StaffAccessServiceTests
    {
        private readonly FakeStaffAccessRepository _repository = new();

        private StaffAccessService Service(int role = 1)
        {
            return new StaffAccessService(_repository, TestData.Token(14, role), NullLogger<StaffAccessService>.Instance);
        }

        [Fact]
        public async Task GetStaffAccess_Found_AnswersTheFeatures()
        {
            var result = await Service().GetStaffAccessAsync(new StaffAccessQueryDTO { StaffId = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Access, result.ResultData);
        }

        [Fact]
        public async Task GetStaffAccess_PersonIsAdmin_SaysEveryModule()
        {
            _repository.Access = new StaffAccessResult { Result = 1, PortalRole = 1 };

            var result = await Service().GetStaffAccessAsync(new StaffAccessQueryDTO { StaffId = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StaffMessages.PersonIsAdmin, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-17, ErrorCodes.UnprocessableEntity, StaffMessages.NoLogin)]
        public async Task GetStaffAccess_Refusal_AnswersTheMappedStatus(int outcome, long status, string message)
        {
            _repository.Access = new StaffAccessResult { Result = outcome };

            var result = await Service().GetStaffAccessAsync(new StaffAccessQueryDTO { StaffId = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-17, ErrorCodes.UnprocessableEntity, StaffMessages.NoLogin)]
        [InlineData(-18, ErrorCodes.UnprocessableEntity, StaffMessages.PersonIsAdmin)]
        public async Task SaveStaffAccess_AnswersTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SaveStaffAccessAsync(new StaffAccessDTO { StaffId = 5, Features = [new StaffAccessItemDTO { FeatureId = 3, AccessLevel = 2 }] });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_StaffRole_AnswersForbiddenWithoutData()
        {
            var read = await Service(2).GetStaffAccessAsync(new StaffAccessQueryDTO { StaffId = 5 });
            var save = await Service(2).SaveStaffAccessAsync(new StaffAccessDTO { StaffId = 5 });

            Assert.Equal(ErrorCodes.Forbidden, read.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, save.StatusCode);
            Assert.Equal(StaffMessages.AdminOnly, save.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_ChoiceToken_AnswersUnAuthorized()
        {
            var service = new StaffAccessService(_repository, TestData.Token(0, 1), NullLogger<StaffAccessService>.Instance);

            var read = await service.GetStaffAccessAsync(new StaffAccessQueryDTO { StaffId = 5 });
            var save = await service.SaveStaffAccessAsync(new StaffAccessDTO { StaffId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, read.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, save.StatusCode);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var read = await Service().GetStaffAccessAsync(new StaffAccessQueryDTO { StaffId = 5 });
            var save = await Service().SaveStaffAccessAsync(new StaffAccessDTO { StaffId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, read.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, save.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, save.StatusMessage);
        }
    }
}
