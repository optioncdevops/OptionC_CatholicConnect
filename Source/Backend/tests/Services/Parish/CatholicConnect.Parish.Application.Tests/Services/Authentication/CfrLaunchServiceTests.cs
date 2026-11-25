namespace CatholicConnect.Parish.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Hand-written fake of ICfrLaunchClient: answers the exchange a test sets and counts the calls.
    /// </summary>
    public sealed class FakeCfrLaunchClient: ICfrLaunchClient
    {
        /// <summary>Gets or sets the answer of the exchange (null = CFR refused the code).</summary>
        public CfrLaunchExchangeResult? Answer { get; set; }

        /// <summary>Gets or sets a value indicating whether the exchange throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of exchanges.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the code of the last exchange.</summary>
        public string? LastCode { get; private set; }

        /// <summary>Records the exchange.</summary>
        /// <param name="code">The one-time code.</param>
        /// <returns>The configured answer.</returns>
        public Task<CfrLaunchExchangeResult?> ExchangeCodeAsync(string code)
        {
            Calls++;
            LastCode = code;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="CfrLaunchService.AuthenticateLaunchAsync"/>: only what CFR proves (the e-mail and the parish the person chose) signs a person in, by ids and with no password; every
    /// other case is a refusal with its own status.
    /// </summary>
    public class CfrLaunchServiceTests
    {
        private const int ParishId = 12;
        private readonly FakeAuthenticationRepository _repository = new() { LaunchUserId = 7 };
        private readonly FakeJwtTokenGenerator _tokens = new();
        private readonly FakeCfrLaunchClient _client = new() { Answer = Exchange() };

        private CfrLaunchService Service(string dioceseAppUrl = "https://chms-diocese.example.org/")
        {
            return new CfrLaunchService(_repository, _tokens, _client, Options.Create(new CfrLaunchRedirectSetting { DioceseAppUrl = dioceseAppUrl }), NullLogger<CfrLaunchService>.Instance);
        }

        private static CfrLaunchExchangeResult Exchange(string? entityType = "parish", int? productEntityId = ParishId)
        {
            return new CfrLaunchExchangeResult { CfrUserId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), Email = " admin@example.org ", Token = "cfr-token", ProductId = Guid.Parse("11111111-2222-3333-4444-555555555555"), EntityType = entityType, EntityId = 900, EntityName = "Name", ProductEntityId = productEntityId };
        }

        private static AccountLookupResult Account(bool isActive = true, bool isLocked = false, int entityId = ParishId)
        {
            return new AccountLookupResult
            {
                Account = new AccountCredentialResult { UserId = 7, DioceseId = 1, DioceseName = "Diocese", ParishId = entityId, ParishName = "Parish", Email = "admin@example.org", FirstName = "First", LastName = "Last", RoleId = 1, RoleName = "Admin", IsActive = isActive, IsLocked = isLocked },
                Roles = [new RoleResult { RoleId = 1, RoleName = "Admin" }],
                Menu = [new MenuFeatureResult { FeatureId = 9, Title = "Menu", RoutePath = "/menu", AccessRight = 1 }]
            };
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_CfrProvesTheEmailAndTheParish_SignsInWithTheCfrValuesForTheWidget()
        {
            _repository.Lookup = Account();

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = " abc " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal(7, data.User.UserId);
            Assert.False(string.IsNullOrEmpty(data.Token));
            Assert.Single(data.Roles);
            Assert.Single(data.Menu);
            Assert.Null(data.RedirectUrl);
            Assert.Equal(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), data.CfrUserId);
            Assert.Equal("admin@example.org", data.CfrEmail);
            Assert.Equal("cfr-token", data.CfrLaunchToken);
            Assert.Equal(Guid.Parse("11111111-2222-3333-4444-555555555555"), data.CfrProductId);
            Assert.Equal(7, _tokens.SignedAccount!.UserId);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_SignsIn_TrimsTheCodeAndLooksTheAccountUpByTheEmailAndTheProductId()
        {
            _repository.Lookup = Account();

            await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = " abc " });

            Assert.Equal("abc", _client.LastCode);
            Assert.Equal("admin@example.org", _repository.LaunchEmail);
            Assert.Equal(ParishId, _repository.LaunchEntityId);
            Assert.Equal(7, _repository.RequestedUserId);
            Assert.Equal(0, _repository.RequestedRoleId);
        }

        [Theory]
        [InlineData("3")]
        [InlineData(" PARISH ")]
        public async Task AuthenticateLaunchAsync_EntityTypeInAnotherSpelling_IsAccepted(string entityType)
        {
            _client.Answer = Exchange(entityType);
            _repository.Lookup = Account();

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_UrlNamesADiocese_AnswersTheDioceseAppAddressWithoutSpendingTheCode()
        {
            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "a b+c", EntityType = "diocese" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("https://chms-diocese.example.org/sso/authorization?code=a%20b%2Bc&entityType=diocese", data.RedirectUrl);
            Assert.True(string.IsNullOrEmpty(data.Token));
            Assert.Equal(0, _client.Calls);
            Assert.Null(_tokens.SignedAccount);
        }

        [Theory]
        [InlineData("2")]
        [InlineData(" Diocese ")]
        public async Task AuthenticateLaunchAsync_DioceseHintInAnotherSpelling_AlsoRedirects(string hint)
        {
            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc", EntityType = hint });

            Assert.NotNull(Assert.IsType<LaunchSignInResult>(result.ResultData).RedirectUrl);
            Assert.Equal(0, _client.Calls);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_UrlNamesADioceseButTheDioceseAppAddressIsNotConfigured_ReturnsInternalServerError()
        {
            var result = await Service(dioceseAppUrl: string.Empty).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc", EntityType = "diocese" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _client.Calls);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_ParishHint_ExchangesTheCodeHere()
        {
            await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc", EntityType = "parish" });

            Assert.Equal(1, _client.Calls);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_CfrRefusesTheCode_ReturnsUnAuthorizedAndIssuesNoToken()
        {
            _client.Answer = null;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishMessages.LaunchFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.LaunchEmail);
            Assert.Null(_tokens.SignedAccount);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("organization")]
        [InlineData("1")]
        public async Task AuthenticateLaunchAsync_NoEntityOrAnOrganizationChosen_ReturnsForbiddenWithTheEntityRequiredMessage(string? entityType)
        {
            _client.Answer = Exchange(entityType);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.LaunchEntityRequired, result.StatusMessage);
            Assert.Null(_repository.LaunchEmail);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_LaunchIsForTheDiocese_ReturnsForbiddenWithTheMismatchMessage()
        {
            _client.Answer = Exchange("diocese");

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.LaunchEntityMismatch, result.StatusMessage);
            Assert.Null(_repository.LaunchEmail);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task AuthenticateLaunchAsync_CfrDoesNotKnowTheProductId_ReturnsForbiddenAndLooksNothingUp(int? productEntityId)
        {
            _client.Answer = Exchange(productEntityId: productEntityId);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.LaunchEntityNotLinked, result.StatusMessage);
            Assert.Null(_repository.LaunchEmail);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoAccountForTheEmailInTheParish_ReturnsNotFound()
        {
            _repository.LaunchUserId = 0;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.LaunchAccountNotFound, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_AccountBelongsToAnotherParish_ReturnsNotFound()
        {
            _repository.Lookup = Account(entityId: 99);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_AccountIsDisabled_ReturnsForbidden()
        {
            _repository.Lookup = Account(isActive: false);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.AccountDisabled, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_AccountIsLocked_ReturnsForbidden()
        {
            _repository.Lookup = Account(isLocked: true);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.AccountLocked, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_CfrCallThrows_ReturnsInternalServerError()
        {
            _client.Throws = true;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NullBody_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AuthenticateLaunchAsync(null!));
        }

        [Fact]
        public void CfrLaunchDTO_HoldsOnlyTheCodeAndTheEntityTypeHint()
        {
            Assert.Equal(["Code", "EntityType"], [.. typeof(CfrLaunchDTO).GetProperties().Select(property => property.Name)]);
        }
    }
}
