namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LoginTransfer
{
    /// <summary>
    /// Tests for <see cref="LoginTransferService.CreateUserTransferAsync"/> (script 924): a transfer for one chosen user of a diocese or a parish carries the id and the address of
    /// the portal, every refusal of the database has its own status and message, an id below 1 or a missing portal address creates nothing, and the creator is never taken from the request.
    /// </summary>
    public class LoginTransferServiceUserTests
    {
        private const string DioceseUrl = "https://diocese.example.org/auto-login";
        private const string ParishUrl = "https://parish.example.org/auto-login";

        private readonly FakeLoginTransferRepository _repository = new();

        private LoginTransferService Service(UserContextData? user = null, string dioceseUrl = DioceseUrl, string parishUrl = ParishUrl)
        {
            return new LoginTransferService(_repository, Options.Create(new LoginTransferSetting { DioceseUrl = dioceseUrl, ParishUrl = parishUrl }), user ?? TestUsers.SignedIn(), NullLogger<LoginTransferService>.Instance);
        }

        [Theory]
        [InlineData(LoginTransferPortal.Diocese, DioceseUrl)]
        [InlineData(LoginTransferPortal.Parish, ParishUrl)]
        public async Task CreateUserTransferAsync_Created_ReturnsTheTransferIdAndThePortalAddressAndPassesBothIds(LoginTransferPortal portal, string url)
        {
            var result = await Service().CreateUserTransferAsync(portal, 12, 345);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.LoginTransferCreated, result.StatusMessage);
            var data = Assert.IsType<LoginTransferCreatedResult>(result.ResultData);
            Assert.Equal("11111111-2222-3333-4444-555555555555", data.TransferId);
            Assert.Equal(url, data.PortalUrl);
            Assert.Equal(portal, _repository.LastPortal);
            Assert.Equal(12, _repository.LastTargetId);
            Assert.Equal(345, _repository.LastUserId);
        }

        [Theory]
        [InlineData(LoginTransferStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(LoginTransferStatus.UserNotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(LoginTransferStatus.Closed, ErrorCodes.Conflict, ParishAcutisMessages.LoginTransferDioceseClosed)]
        [InlineData(LoginTransferStatus.UserBlocked, ErrorCodes.Conflict, ParishAcutisMessages.LoginTransferUserBlocked)]
        public async Task CreateUserTransferAsync_DatabaseRefuses_ReturnsTheStatusAndMessageOfTheReason(LoginTransferStatus status, int code, string message)
        {
            _repository.Transfer = new LoginTransferResult { TransferId = null, StatusCode = (int)status };

            var result = await Service().CreateUserTransferAsync(LoginTransferPortal.Diocese, 12, 345);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateUserTransferAsync_NothingComesBack_ReturnsNotFound()
        {
            _repository.Transfer = null;

            var result = await Service().CreateUserTransferAsync(LoginTransferPortal.Parish, 5, 345);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task CreateUserTransferAsync_CreatedWithoutAnId_IsNotAnAnswerOfSuccess()
        {
            _repository.Transfer = new LoginTransferResult { TransferId = null, StatusCode = (int)LoginTransferStatus.Created };

            var result = await Service().CreateUserTransferAsync(LoginTransferPortal.Parish, 5, 345);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(0, 345)]
        [InlineData(-1, 345)]
        [InlineData(12, 0)]
        [InlineData(12, -1)]
        public async Task CreateUserTransferAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id, int userId)
        {
            var result = await Service().CreateUserTransferAsync(LoginTransferPortal.Diocese, id, userId);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CreateUserTransferAsync_NoSignedInUser_ReturnsUnAuthorizedAndAsksNothing()
        {
            var result = await Service(TestUsers.Anonymous()).CreateUserTransferAsync(LoginTransferPortal.Diocese, 12, 345);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(LoginTransferPortal.Diocese)]
        [InlineData(LoginTransferPortal.Parish)]
        public async Task CreateUserTransferAsync_PortalAddressNotConfigured_ReturnsInternalServerErrorAndCreatesNothing(LoginTransferPortal portal)
        {
            var result = await Service(null, string.Empty, string.Empty).CreateUserTransferAsync(portal, 12, 345);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CreateUserTransferAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CreateUserTransferAsync(LoginTransferPortal.Parish, 5, 345);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void UserBlockedMessage_IsATitleCaseSentenceThatEndsWithAPeriod()
        {
            string message = ParishAcutisMessages.LoginTransferUserBlocked;

            Assert.EndsWith(".", message, StringComparison.Ordinal);
            Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(char.IsUpper(word[0]), word));
        }
    }
}
