namespace CatholicConnect.Diocese.Application.Tests.Services.BishopMessage
{
    /// <summary>
    /// Tests for <see cref="BishopMessageService"/>: every outcome of the Bishop's Message page with its status code and message.
    /// </summary>
    public class BishopMessageServiceTests
    {
        private readonly FakeBishopMessageRepository _repository = new();

        private BishopMessageService Service(UserContextData? user = null)
        {
            return new BishopMessageService(_repository, user ?? TestUsers.SignedIn(), NullLogger<BishopMessageService>.Instance);
        }

        [Fact]
        public async Task GetMessageAsync_MessageSaved_ReturnsIt()
        {
            _repository.Message = new BishopMessageResult { Message = "Peace." };

            var result = await Service().GetMessageAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Message, result.ResultData);
        }

        [Fact]
        public async Task GetMessageAsync_NoMessageYet_ReturnsAnEmptyMessageNotNotFound()
        {
            var result = await Service().GetMessageAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(string.Empty, Assert.IsType<BishopMessageResult>(result.ResultData).Message);
        }

        [Fact]
        public async Task GetMessageAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMessageAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMessageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMessageAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMessageAsync_Saved_ReturnsSavedSuccessfully()
        {
            var result = await Service().SaveMessageAsync(new BishopMessageDTO { Message = "Peace." });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMessageAsync_ProcedureAnswersZero_ReturnsSaveFailed()
        {
            _repository.SaveResult = 0;

            var result = await Service().SaveMessageAsync(new BishopMessageDTO { Message = "Peace." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMessageAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SaveMessageAsync(new BishopMessageDTO { Message = "Peace." });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveMessageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveMessageAsync(new BishopMessageDTO { Message = "Peace." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
