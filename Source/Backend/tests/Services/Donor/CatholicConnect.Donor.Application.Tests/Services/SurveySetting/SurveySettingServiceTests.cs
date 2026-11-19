namespace CatholicConnect.Donor.Application.Tests.Services.SurveySetting
{
    /// <summary>
    /// Tests of SurveySettingService: the read (both enabled without a row) and every outcome of a save; a 500 for every exception.
    /// </summary>
    public class SurveySettingServiceTests
    {
        private readonly FakeSurveyAnswerRepository _repository = new();

        /// <summary>Builds the service as an Admin of organisation 1040.</summary>
        /// <returns>The service.</returns>
        private SurveySettingService Service()
        {
            return new SurveySettingService(_repository, new UserContextData { UserId = 12, OrganizationId = 1040, RoleId = 2 }, NullLogger<SurveySettingService>.Instance);
        }

        /// <summary>The read answers 200 with the settings.</summary>
        [Fact]
        public async Task GetAsync_Success_ReturnsTheSettings()
        {
            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.True(Assert.IsType<SurveySettingResult>(result.ResultData).IsDefaultEnabled);
        }

        /// <summary>Every outcome of a save maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)SurveyOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)SurveyOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SaveAsync(new SurveySettingDTO { IsEventEnabled = true });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>An exception of the repository answers 500 for both methods.</summary>
        [Fact]
        public async Task AnyMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SaveAsync(new SurveySettingDTO())).StatusCode);
        }
    }
}
