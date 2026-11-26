namespace CatholicConnect.Parish.Application.Tests.Services.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="FamilyTransferService"/>: every outcome of the targets, the history and the transfer with its exact status code and message, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class FamilyTransferServiceTests
    {
        private readonly FakeFamilyTransferRepository _repository = new();

        private FamilyTransferService Service(UserContextData? user = null)
        {
            return new FamilyTransferService(_repository, user ?? TestUsers.SignedIn(), NullLogger<FamilyTransferService>.Instance);
        }

        [Fact]
        public async Task GetTargetsAsync_Targets_ReturnsSuccess()
        {
            _repository.Targets = [new TransferTargetResult { Id = 13, Name = "St. Joseph" }];

            var result = await Service().GetTargetsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Targets, result.ResultData);
        }

        [Fact]
        public async Task GetTargetsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetTargetsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTargetsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTargetsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetHistoryAsync_Transfers_ReturnsSuccessAndPassesTheFamily()
        {
            var result = await Service().GetHistoryAsync(6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.History, result.ResultData);
            Assert.Equal(6, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(FamilyTransferStatus.Done, ErrorCodes.Success, ParishMessages.TransferredSuccessfully)]
        [InlineData(FamilyTransferStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyTransferStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.TransferParishInvalid)]
        [InlineData(FamilyTransferStatus.MissionParishInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.TransferMissionParishInvalid)]
        [InlineData(FamilyTransferStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.TransferCodeExists)]
        [InlineData(FamilyTransferStatus.MemberCodeExists, ErrorCodes.Conflict, ParishMessages.TransferMemberCodeExists)]
        public async Task TransferAsync_Outcome_ReturnsTheStatusAndMessage(FamilyTransferStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status };
            var input = new FamilyTransferDTO { FamilyId = 6, ToParishId = 13, PastorFeedback = "Moved." };

            var result = await Service().TransferAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task TransferAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).TransferAsync(new FamilyTransferDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task TransferAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().TransferAsync(new FamilyTransferDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetHistoryAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetHistoryAsync(6);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetHistoryAsync(6);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
