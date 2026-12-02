namespace CatholicConnect.Event.Application.Tests.Services.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationService"/>: the settings and the form are read with their not-found answer, every outcome of every write maps to its exact
    /// status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class RegistrationServiceTests
    {
        private readonly FakeRegistrationRepository _repository = new();

        private RegistrationService Service(UserContextData? user = null)
        {
            return new RegistrationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<RegistrationService>.Instance);
        }

        [Fact]
        public async Task GetRegistrationSettingAsync_EventOfTheParish_ReturnsTheSettings()
        {
            var result = await Service().GetRegistrationSettingAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Settings, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetRegistrationSettingAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Settings = null;

            var result = await Service().GetRegistrationSettingAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetRegistrationSettingAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetRegistrationSettingAsync(3);
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().GetRegistrationSettingAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        [Fact]
        public async Task GetRegistrationFormAsync_EventOfTheParish_ReturnsTheForm()
        {
            _repository.Form = new RegistrationFormResult { EventName = "Retreat", Questions = [new RegistrationQuestionResult { Id = 1, Label = "Diet" }] };

            var result = await Service().GetRegistrationFormAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
        }

        [Fact]
        public async Task GetRegistrationFormAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetRegistrationFormAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetRegistrationFormAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetRegistrationFormAsync(3);
            _repository.Throws = true;
            var failed = await Service().GetRegistrationFormAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.RegistrationPeriodInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, EventMessages.RegistrationMaxAboveCapacity)]
        public async Task SaveRegistrationSettingAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };
            var input = new RegistrationSettingDTO { IsRegistrationEnabled = true, StartDate = "2030-01-01", EndDate = "2030-01-05", MaxRegistrations = 80 };

            var result = await Service().SaveRegistrationSettingAsync(3, input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SaveRegistrationSettingAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).SaveRegistrationSettingAsync(3, new RegistrationSettingDTO());
            _repository.Throws = true;
            var failed = await Service().SaveRegistrationSettingAsync(3, new RegistrationSettingDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.QuestionNotOfEvent)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled)]
        [InlineData(-15, ErrorCodes.Conflict, EventMessages.RegistrationQuestionsLocked)]
        [InlineData(-5, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveRegistrationFormAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };
            var input = new RegistrationFormDTO { Title = "Sign Up", Questions = [new RegistrationQuestionDTO { Label = "Diet", InputType = 1 }] };

            var result = await Service().SaveRegistrationFormAsync(3, input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SaveRegistrationFormAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).SaveRegistrationFormAsync(3, new RegistrationFormDTO());
            _repository.Throws = true;
            var failed = await Service().SaveRegistrationFormAsync(3, new RegistrationFormDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled)]
        [InlineData(-15, ErrorCodes.Conflict, EventMessages.RegistrationQuestionsLocked)]
        [InlineData(-2, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteRegistrationQuestionAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().DeleteRegistrationQuestionAsync(3, 4);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteRegistrationQuestionAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).DeleteRegistrationQuestionAsync(3, 4);
            _repository.Throws = true;
            var failed = await Service().DeleteRegistrationQuestionAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
