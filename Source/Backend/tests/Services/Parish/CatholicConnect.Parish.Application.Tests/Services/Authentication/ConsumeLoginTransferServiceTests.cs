namespace CatholicConnect.Parish.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService.ConsumeLoginTransferAsync"/>: a transfer made by an Acutis administrator signs in as the administrator of a parish
    /// with the same answer as the sign-in, and every failure gives one UnAuthorized answer that reveals nothing.
    /// </summary>
    public class ConsumeLoginTransferServiceTests
    {
        private static readonly Guid _transferId = Guid.Parse("11111111-2222-3333-4444-555555555555");

        private readonly FakeAuthenticationRepository _repository = new() { TransferUserId = 7 };
        private readonly FakeJwtTokenGenerator _tokens = new();

        private AuthenticationService Service()
        {
            return new AuthenticationService(_repository, _tokens, TestUsers.Anonymous(), NullLogger<AuthenticationService>.Instance);
        }

        private static AccountLookupResult Account(bool isActive = true, bool isLocked = false)
        {
            return new AccountLookupResult
            {
                Account = new AccountCredentialResult { UserId = 7, DioceseId = 1, DioceseName = "Diocese", ParishId = 12, ParishName = "Parish", Email = "admin@example.org", FirstName = "First", LastName = "Last", RoleId = 1, RoleName = "Admin", IsActive = isActive, IsLocked = isLocked },
                Roles = [new RoleResult { RoleId = 1, RoleName = "Admin" }],
                Menu = [new MenuFeatureResult { FeatureId = 9, Title = "Menu", RoutePath = "/menu", AccessRight = 1 }]
            };
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_UsableTransfer_SignsInAsTheAccountWithTheSignInAnswer()
        {
            _repository.Lookup = Account();

            var result = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal(7, data.User.UserId);
            Assert.False(string.IsNullOrEmpty(data.Token));
            Assert.Single(data.Roles);
            Assert.Single(data.Menu);
            Assert.Equal(7, _tokens.SignedAccount!.UserId);
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_UsableTransfer_ConsumesTheGivenIdAndLoadsTheAccountOfTheTransferWithItsPrimaryRole()
        {
            _repository.Lookup = Account();

            await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(_transferId, _repository.ConsumedTransferId);
            Assert.Equal(7, _repository.RequestedUserId);
            Assert.Equal(0, _repository.RequestedRoleId);
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_UnknownUsedExpiredOrOtherPortalTransfer_ReturnsUnAuthorizedAndIssuesNoToken()
        {
            _repository.TransferUserId = 0;
            _repository.Lookup = Account();

            var result = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_AccountOfAnotherPortalOrMissing_ReturnsUnAuthorized()
        {
            _repository.Lookup = new AccountLookupResult();

            var result = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Null(_tokens.SignedAccount);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task ConsumeLoginTransferAsync_DisabledOrLockedAccount_ReturnsTheSameUnAuthorizedAnswer(bool isActive, bool isLocked)
        {
            _repository.Lookup = Account(isActive, isLocked);

            var result = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_EveryFailure_GivesTheSameStatusAndMessage()
        {
            _repository.TransferUserId = 0;
            var unknown = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });
            _repository.TransferUserId = 7;
            _repository.Lookup = Account(isActive: false);
            var disabled = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(unknown.StatusCode, disabled.StatusCode);
            Assert.Equal(unknown.StatusMessage, disabled.StatusMessage);
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ConsumeLoginTransferAsync(new ConsumeLoginTransferDTO { TransferId = _transferId });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ConsumeLoginTransferAsync_NullBody_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ConsumeLoginTransferAsync(null!));
        }

        [Fact]
        public void SignInResult_NeverCarriesATransferIdOrAPassword()
        {
            string[] names = [.. typeof(SignInResult).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.Contains("Transfer", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
        }
    }
}
