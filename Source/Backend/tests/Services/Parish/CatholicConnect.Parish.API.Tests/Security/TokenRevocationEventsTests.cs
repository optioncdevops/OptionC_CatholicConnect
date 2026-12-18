namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="TokenRevocationEvents"/>: a validated token whose id is on the deny list fails, a token that is not on it passes, the id and expiry of the token are
    /// kept on the request for Sign Out, a token without an id is left alone, and the registration adds the check to the bearer scheme.
    /// </summary>
    public class TokenRevocationEventsTests
    {
        private readonly FakeDenyList _denyList = new();

        /// <summary>A validated token on a request whose services hold the deny list.</summary>
        /// <param name="tokenId">The jti claim, or null for a token without one.</param>
        /// <returns>The context.</returns>
        private TokenValidatedContext Context(string? tokenId)
        {
            var services = new ServiceCollection();
            services.AddSingleton<ITokenRevocationRepository>(_denyList);
            var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            var claims = new Dictionary<string, object> { ["UserId"] = "7" };
            if (tokenId is not null)
            {
                claims["jti"] = tokenId;
            }

            var token = new JsonWebToken(new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor { Expires = DateTime.UtcNow.AddMinutes(5), Claims = claims }));
            return new TokenValidatedContext(http, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), new JwtBearerOptions()) { SecurityToken = token, Principal = new ClaimsPrincipal(new ClaimsIdentity("test")) };
        }

        /// <summary>A signed-out token is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task OnTokenValidatedAsync_RevokedToken_Fails()
        {
            _denyList.Ids.Add("gone");
            var context = Context("gone");

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.NotNull(context.Result);
            Assert.False(context.Result.Succeeded);
            Assert.Equal(ParishMessages.TokenRevoked, context.Result.Failure?.Message);
        }

        /// <summary>A token that is not on the list passes; its id and expiry stay on the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task OnTokenValidatedAsync_TokenNotOnTheList_PassesAndKeepsIdAndExpiry()
        {
            var context = Context("alive");

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.Null(context.Result);
            Assert.Equal("alive", context.HttpContext.Items[TokenRevocationEvents.TokenIdItem]);
            Assert.IsType<DateTime>(context.HttpContext.Items[TokenRevocationEvents.TokenExpiryItem]);
        }

        /// <summary>A token without an id (issued before the claim existed) passes and the list is not asked.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task OnTokenValidatedAsync_TokenWithoutAnId_IsLeftAlone()
        {
            var context = Context(null);

            await TokenRevocationEvents.OnTokenValidatedAsync(context);

            Assert.Null(context.Result);
            Assert.Equal(0, _denyList.Asked);
            Assert.False(context.HttpContext.Items.ContainsKey(TokenRevocationEvents.TokenIdItem));
        }

        /// <summary>The registration adds the check to the bearer scheme and keeps the handler that was there.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddTokenRevocation_AddsTheCheckToTheBearerScheme()
        {
            bool earlierRan = false;
            var services = new ServiceCollection();
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Events = new JwtBearerEvents
            {
                OnTokenValidated = _ =>
                {
                    earlierRan = true;
                    return Task.CompletedTask;
                }
            });
            services.AddTokenRevocation();
            var options = services.BuildServiceProvider().GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
            _denyList.Ids.Add("gone");
            var context = Context("gone");

            await options.Events.TokenValidated(context);

            Assert.True(earlierRan);
            Assert.NotNull(context.Result);
            Assert.False(context.Result.Succeeded);
        }

        /// <summary>The current token reads the items of the request and is empty without one.</summary>
        [Fact]
        public void CurrentToken_ReadsTheItemsOfTheRequest()
        {
            var expiry = new DateTime(2031, 2, 3, 0, 0, 0, DateTimeKind.Utc);
            var http = new DefaultHttpContext();
            http.Items[TokenRevocationEvents.TokenIdItem] = "abc";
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

            /// <summary>Gets the number of questions.</summary>
            public int Asked { get; private set; }

            /// <summary>Asks whether the token id is on the list.</summary>
            /// <param name="tokenId">The token id.</param>
            /// <returns>True when it is on the list.</returns>
            public Task<bool> IsRevokedAsync(string tokenId)
            {
                Asked++;
                return Task.FromResult(Ids.Contains(tokenId));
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
