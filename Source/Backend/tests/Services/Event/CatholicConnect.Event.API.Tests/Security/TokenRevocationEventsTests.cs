using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="TokenRevocationEvents"/> (QA D68): a validated token whose id is on the deny list fails, a token that is not on it passes, and the id and expiry
    /// of every token are kept on the request for Sign Out; a token without an id is left alone.
    /// </summary>
    public class TokenRevocationEventsTests
    {
        private readonly FakeDenyList _denyList = new();

        private TokenValidatedContext Context(string? tokenId, DateTime? issuedAt = null, string scheme = "Bearer")
        {
            var services = new ServiceCollection();
            services.AddSingleton<ITokenRevocationRepository>(_denyList);
            var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            var claims = new Dictionary<string, object> { ["UserId"] = "7" };
            if (tokenId is not null)
            {
                claims["jti"] = tokenId;
            }

            var descriptor = new SecurityTokenDescriptor { Expires = DateTime.UtcNow.AddMinutes(5), IssuedAt = issuedAt ?? DateTime.UtcNow, Claims = claims };
            var token = new JsonWebToken(new JsonWebTokenHandler().CreateToken(descriptor));
            return new TokenValidatedContext(http, new AuthenticationScheme(scheme, null, typeof(JwtBearerHandler)), new JwtBearerOptions()) { SecurityToken = token, Principal = new ClaimsPrincipal(new ClaimsIdentity("test")) };
        }

        [Fact]
        public async Task OnTokenValidatedAsync_TokenIssuedBeforeTheCutoff_Fails()
        {
            _denyList.Cutoff = DateTime.UtcNow;
            var context = Context("old", DateTime.UtcNow.AddMinutes(-5));

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.NotNull(context.Result);
            Assert.False(context.Result.Succeeded);
        }

        [Fact]
        public async Task OnTokenValidatedAsync_TokenIssuedAfterTheCutoff_Passes()
        {
            _denyList.Cutoff = DateTime.UtcNow.AddMinutes(-5);
            var context = Context("fresh", DateTime.UtcNow);

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.Null(context.Result);
        }

        [Fact]
        public async Task OnTokenValidatedAsync_ParticipantToken_IgnoresTheStaffCutoff()
        {
            _denyList.Cutoff = DateTime.UtcNow;
            var context = Context("mine", DateTime.UtcNow.AddMinutes(-5), ParticipantAuthentication.Scheme);

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.Null(context.Result);
        }

        [Fact]
        public async Task OnTokenValidatedAsync_RevokedToken_FailsAndKeepsTheIdOnTheRequest()
        {
            _denyList.Ids.Add("gone");
            var context = Context("gone");

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.NotNull(context.Result);
            Assert.False(context.Result.Succeeded);
            Assert.Equal("gone", context.HttpContext.Items[TokenRevocationEvents.TokenIdItem]);
        }

        [Fact]
        public async Task OnTokenValidatedAsync_TokenNotOnTheList_PassesAndKeepsIdAndExpiry()
        {
            var context = Context("alive");

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.Null(context.Result);
            Assert.Equal("alive", context.HttpContext.Items[TokenRevocationEvents.TokenIdItem]);
            Assert.IsType<DateTime>(context.HttpContext.Items[TokenRevocationEvents.TokenExpiryItem]);
        }

        [Fact]
        public async Task OnTokenValidatedAsync_TokenWithoutAnId_IsLeftAlone()
        {
            var context = Context(null);

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.Null(context.Result);
            Assert.False(context.HttpContext.Items.ContainsKey(TokenRevocationEvents.TokenIdItem));
        }

        [Fact]
        public void CurrentToken_ReadsTheItemsOfTheRequest()
        {
            var http = new DefaultHttpContext();
            http.Items[TokenRevocationEvents.TokenIdItem] = "abc";
            var expiry = new DateTime(2031, 2, 3, 0, 0, 0, DateTimeKind.Utc);
            http.Items[TokenRevocationEvents.TokenExpiryItem] = expiry;
            var current = new CurrentToken(new HttpContextAccessor { HttpContext = http });
            string currentId = current.TokenId;
            var currentExpiry = current.ExpiresAtUtc;
            var none = new CurrentToken(new HttpContextAccessor { HttpContext = null });

            Assert.Equal("abc", currentId);
            Assert.Equal(expiry, currentExpiry);
            Assert.Equal(string.Empty, none.TokenId);
            Assert.Equal(DateTime.MinValue, none.ExpiresAtUtc);
        }

        /// <summary>
        /// Hand-written fake of ITokenRevocationRepository holding the token ids that are on the deny list.
        /// </summary>
        private sealed class FakeDenyList: ITokenRevocationRepository
        {
            /// <summary>Gets the token ids on the list.</summary>
            public HashSet<string> Ids { get; } = [];

            /// <summary>Asks whether the token id is on the list.</summary>
            /// <param name="tokenId">The token id.</param>
            /// <returns>True when it is on the list.</returns>
            public Task<bool> IsRevokedAsync(string tokenId)
            {
                return Task.FromResult(Ids.Contains(tokenId));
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

            /// <summary>Puts the token id on the list.</summary>
            /// <param name="tokenId">The token id.</param>
            /// <param name="expiresAtUtc">Ignored.</param>
            /// <returns>One.</returns>
            public Task<int> RevokeAsync(string tokenId, DateTime expiresAtUtc)
            {
                Ids.Add(tokenId);
                return Task.FromResult(1);
            }
        }
    }
}
