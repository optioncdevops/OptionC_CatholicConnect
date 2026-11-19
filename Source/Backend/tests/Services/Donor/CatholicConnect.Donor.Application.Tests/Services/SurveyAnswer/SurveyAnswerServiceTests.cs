namespace CatholicConnect.Donor.Application.Tests.Services.SurveyAnswer
{
    /// <summary>
    /// Tests of SurveyAnswerService: the survey of an event (offered, nothing offered = 200 without data, an event the caller may not see = 404);
    /// the answered list; the read-only answers (404 without answers); every outcome of a save (one response per donor, survey and event, legacy
    /// defect 8); a 500 for every exception.
    /// </summary>
    public class SurveyAnswerServiceTests
    {
        private readonly FakeSurveyAnswerRepository _repository = new();

        /// <summary>Builds the service as donor 1396.</summary>
        /// <returns>The service.</returns>
        private SurveyAnswerService Service()
        {
            return new SurveyAnswerService(_repository, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, NullLogger<SurveyAnswerService>.Instance);
        }

        /// <summary>An offered survey is answered with 200 and the survey; nothing offered with 200 and no data; an event he may not see with 404.</summary>
        [Fact]
        public async Task GetForEventAsync_Cases_MapToTheirAnswer()
        {
            var offered = await Service().GetForEventAsync(new SurveyEventDTO { EventId = 27 });
            _repository.Offer = new SurveyOfferResult { EventId = 27 };
            var nothing = await Service().GetForEventAsync(new SurveyEventDTO { EventId = 27 });
            _repository.Offer = null;
            var hidden = await Service().GetForEventAsync(new SurveyEventDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.Success, offered.StatusCode);
            Assert.Equal(4, Assert.IsType<SurveyToAnswerResult>(offered.ResultData).SurveyId);
            Assert.Equal(ErrorCodes.Success, nothing.StatusCode);
            Assert.Null(nothing.ResultData);
            Assert.Equal(ErrorCodes.NotFound, hidden.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, hidden.StatusMessage);
        }

        /// <summary>The answered list answers 200; the read-only answers 200, or 404 without answers.</summary>
        [Fact]
        public async Task Reads_AnswerTheirStatus()
        {
            var mine = await Service().GetMineAsync(new SurveyQueryDTO());
            var answers = await Service().GetMyAnswersAsync(new SurveyAnswerKeyDTO { SurveyId = 4, EventId = 27 });
            _repository.Answers = null;
            var none = await Service().GetMyAnswersAsync(new SurveyAnswerKeyDTO { SurveyId = 4, EventId = 27 });

            Assert.Equal(ErrorCodes.Success, mine.StatusCode);
            Assert.Equal(ErrorCodes.Success, answers.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
        }

        /// <summary>Every outcome of a save maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)SurveyOutcome.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData((int)SurveyOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)SurveyOutcome.AlreadyAnswered, ErrorCodes.Conflict, DonorMessages.SurveyAlreadyAnswered)]
        [InlineData((int)SurveyOutcome.SingleChoiceMany, ErrorCodes.UnprocessableEntity, DonorMessages.SurveySingleOption)]
        [InlineData((int)SurveyOutcome.AnswerMismatch, ErrorCodes.UnprocessableEntity, DonorMessages.SurveyAnswerMismatch)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SaveAsync(new SurveyAnswerSaveDTO { SurveyId = 4, EventId = 27 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>An exception of the repository answers 500 for every method.</summary>
        [Fact]
        public async Task AnyMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            ResultArgs[] results = [await Service().GetForEventAsync(new SurveyEventDTO()), await Service().GetMineAsync(new SurveyQueryDTO()), await Service().GetMyAnswersAsync(new SurveyAnswerKeyDTO()), await Service().SaveAsync(new SurveyAnswerSaveDTO())];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
