namespace CatholicConnect.Parish.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="SignOutService"/>: the token of the request goes on the deny list with its expiry, a token without an id is answered as signed out with nothing
    /// stored, a failing repository answers the internal-server error, and the repository sends the ActionId, the id and the expiry.
    /// </summary>
    public class SignOutServiceTests
    {
        private static readonly DateTime _expiry = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly FakeRevocationRepository _repository = new();

        /// <summary>The service under test.</summary>
        /// <param name="tokenId">The id of the token of the request.</param>
        /// <returns>The service.</returns>
        private SignOutService Service(string tokenId = "abc123")
        {
            return new SignOutService(_repository, new FakeCurrentToken { TokenId = tokenId, ExpiresAtUtc = _expiry }, NullLogger<SignOutService>.Instance);
        }

        /// <summary>The token id is stored with the expiry of the token.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SignOutAsync_TokenWithAnId_RevokesItUntilItExpires()
        {
            var result = await Service().SignOutAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SignedOut, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([("abc123", _expiry)], _repository.Revoked);
        }

        /// <summary>A token without an id cannot be listed: nothing is stored and the answer is success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SignOutAsync_TokenWithoutAnId_StoresNothingAndSucceeds()
        {
            var result = await Service(string.Empty).SignOutAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_repository.Revoked);
        }

        /// <summary>A failing repository answers the internal-server error.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SignOutAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignOutAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>The repository sends ActionId 1 with the id and the expiry to revoke, and ActionId 2 with the id to ask.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheActionTheIdAndTheExpiry()
        {
            var handler = new RecordingDapperHandler();
            var repository = new TokenRevocationRepository(handler);

            await repository.RevokeAsync("abc123", _expiry);
            bool revoked = await repository.IsRevokedAsync("abc123");

            Assert.False(revoked);
            Assert.Equal([1, 2], handler.Calls.Select(call => call.Parameters.Get<int>(Params.Common.ActionId)));
            Assert.All(handler.Calls, call => Assert.Equal("abc123", call.Parameters.Get<string>(Params.Authentication.Jti)));
            Assert.Equal(_expiry, handler.Calls[0].Parameters.Get<DateTime>(Params.Authentication.ExpiresAtUtc));
        }
    }

    /// <summary>
    /// Hand-written fake of ITokenRevocationRepository: records the tokens revoked and answers the ids it was told are revoked.
    /// </summary>
    public sealed class FakeRevocationRepository: ITokenRevocationRepository
    {
        /// <summary>Gets the token ids and expiry times revoked, in order.</summary>
        public List<(string TokenId, DateTime ExpiresAtUtc)> Revoked { get; } = [];

        /// <summary>Gets or sets a value indicating whether RevokeAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Asks whether the token id was revoked through this fake.</summary>
        /// <param name="tokenId">The token id.</param>
        /// <returns>True when it was revoked.</returns>
        public Task<bool> IsRevokedAsync(string tokenId)
        {
            return Task.FromResult(Revoked.Exists(item => item.TokenId == tokenId));
        }

        /// <summary>Records the revocation, or throws when told to.</summary>
        /// <param name="tokenId">The token id.</param>
        /// <param name="expiresAtUtc">The expiry time.</param>
        /// <returns>One.</returns>
        public Task<int> RevokeAsync(string tokenId, DateTime expiresAtUtc)
        {
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            Revoked.Add((tokenId, expiresAtUtc));
            return Task.FromResult(1);
        }
    }

    /// <summary>
    /// Hand-written fake of ICurrentToken with settable values.
    /// </summary>
    public sealed class FakeCurrentToken: ICurrentToken
    {
        /// <summary>Gets or sets the token id.</summary>
        public string TokenId { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry time.</summary>
        public DateTime ExpiresAtUtc { get; set; }
    }
}
