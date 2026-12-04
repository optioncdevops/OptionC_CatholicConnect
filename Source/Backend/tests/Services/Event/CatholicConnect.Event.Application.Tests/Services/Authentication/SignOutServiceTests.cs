namespace CatholicConnect.Event.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="SignOutService"/> (QA D68): the token of the request goes on the deny list with its expiry, a token without an id is answered as signed out
    /// with nothing stored, and a failing repository answers the internal-server error.
    /// </summary>
    public class SignOutServiceTests
    {
        private readonly FakeRevocationRepository _repository = new();
        private readonly FakeCurrentToken _token = new() { TokenId = "abc123", ExpiresAtUtc = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

        private SignOutService Service()
        {
            return new SignOutService(_repository, _token, NullLogger<SignOutService>.Instance);
        }

        [Fact]
        public async Task SignOutAsync_TokenWithAnId_RevokesItUntilItExpires()
        {
            var result = await Service().SignOutAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.SignedOut, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([("abc123", _token.ExpiresAtUtc)], _repository.Revoked);
        }

        [Fact]
        public async Task SignOutAsync_TokenWithoutAnId_StoresNothingAndSucceeds()
        {
            _token.TokenId = string.Empty;

            var result = await Service().SignOutAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_repository.Revoked);
        }

        [Fact]
        public async Task SignOutAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignOutAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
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

        /// <summary>Gets or sets the cut-off answered by GetCutoffAsync.</summary>
        public DateTime? Cutoff { get; set; }

        /// <summary>Answers the configured cut-off.</summary>
        /// <param name="userId">Ignored.</param>
        /// <returns>The cut-off, or null.</returns>
        public Task<DateTime?> GetCutoffAsync(int userId)
        {
            return Task.FromResult(Cutoff);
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
