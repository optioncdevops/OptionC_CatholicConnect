namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LoginTransfer
{
    /// <summary>
    /// Tests for <see cref="LoginTransferService"/>: a transfer carries the id and the address of the portal, every refusal of the database has its own status and message,
    /// a missing portal address is a configuration fault that creates nothing, and the creator is never taken from the request.
    /// </summary>
    public class LoginTransferServiceTests
    {
        private const string DioceseUrl = "https://diocese.example.org/auto-login";
        private const string ParishUrl = "https://parish.example.org/auto-login";

        private readonly FakeLoginTransferRepository _repository = new();

        private LoginTransferService Service(UserContextData? user = null, string dioceseUrl = DioceseUrl, string parishUrl = ParishUrl)
        {
            return new LoginTransferService(_repository, Options.Create(new LoginTransferSetting { DioceseUrl = dioceseUrl, ParishUrl = parishUrl }), user ?? TestUsers.SignedIn(), NullLogger<LoginTransferService>.Instance);
        }

        [Fact]
        public async Task CreateTransferAsync_Diocese_ReturnsTheTransferIdAndTheDioceseAddress()
        {
            var result = await Service().CreateTransferAsync(LoginTransferPortal.Diocese, 12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.LoginTransferCreated, result.StatusMessage);
            var data = Assert.IsType<LoginTransferCreatedResult>(result.ResultData);
            Assert.Equal("11111111-2222-3333-4444-555555555555", data.TransferId);
            Assert.Equal(DioceseUrl, data.PortalUrl);
            Assert.Equal(LoginTransferPortal.Diocese, _repository.LastPortal);
            Assert.Equal(12, _repository.LastTargetId);
        }

        [Fact]
        public async Task CreateTransferAsync_Parish_ReturnsTheParishAddress()
        {
            var result = await Service().CreateTransferAsync(LoginTransferPortal.Parish, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishUrl, Assert.IsType<LoginTransferCreatedResult>(result.ResultData).PortalUrl);
            Assert.Equal(LoginTransferPortal.Parish, _repository.LastPortal);
            Assert.Equal(5, _repository.LastTargetId);
        }

        [Theory]
        [InlineData(LoginTransferStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(LoginTransferStatus.Closed, ErrorCodes.Conflict, ParishAcutisMessages.LoginTransferDioceseClosed)]
        [InlineData(LoginTransferStatus.NoAdministrator, ErrorCodes.Conflict, ParishAcutisMessages.LoginTransferNoAdministrator)]
        [InlineData(LoginTransferStatus.AdministratorBlocked, ErrorCodes.Conflict, ParishAcutisMessages.LoginTransferAdministratorBlocked)]
        public async Task CreateTransferAsync_DatabaseRefuses_ReturnsTheStatusAndMessageOfTheReason(LoginTransferStatus status, int code, string message)
        {
            _repository.Transfer = new LoginTransferResult { TransferId = null, StatusCode = (int)status };

            var result = await Service().CreateTransferAsync(LoginTransferPortal.Diocese, 12);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateTransferAsync_NothingComesBack_ReturnsNotFound()
        {
            _repository.Transfer = null;

            var result = await Service().CreateTransferAsync(LoginTransferPortal.Parish, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task CreateTransferAsync_CreatedWithoutAnId_IsNotAnAnswerOfSuccess()
        {
            _repository.Transfer = new LoginTransferResult { TransferId = null, StatusCode = (int)LoginTransferStatus.Created };

            var result = await Service().CreateTransferAsync(LoginTransferPortal.Parish, 5);

            Assert.NotEqual(ErrorCodes.Success, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateTransferAsync_NoSignedInUser_ReturnsUnAuthorizedAndAsksNothing()
        {
            var result = await Service(TestUsers.Anonymous()).CreateTransferAsync(LoginTransferPortal.Diocese, 12);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(LoginTransferPortal.Diocese)]
        [InlineData(LoginTransferPortal.Parish)]
        public async Task CreateTransferAsync_PortalAddressNotConfigured_ReturnsInternalServerErrorAndCreatesNothing(LoginTransferPortal portal)
        {
            var result = await Service(null, string.Empty, string.Empty).CreateTransferAsync(portal, 12);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CreateTransferAsync_OnlyTheOtherPortalAddressMissing_StillWorksForThisPortal()
        {
            var result = await Service(null, DioceseUrl, string.Empty).CreateTransferAsync(LoginTransferPortal.Diocese, 12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task CreateTransferAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CreateTransferAsync(LoginTransferPortal.Diocese, 12);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void Messages_AreTitleCaseSentencesThatEndWithAPeriod()
        {
            foreach (string message in new[] { ParishAcutisMessages.LoginTransferCreated, ParishAcutisMessages.LoginTransferDioceseClosed, ParishAcutisMessages.LoginTransferNoAdministrator, ParishAcutisMessages.LoginTransferAdministratorBlocked })
            {
                Assert.EndsWith(".", message, StringComparison.Ordinal);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(char.IsUpper(word[0]), word));
            }
        }
    }
}
