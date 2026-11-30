namespace CatholicConnect.Report.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="ReportPortalSession"/>: a sign-in sets an HttpOnly, Secure, SameSite=Strict cookie holding a token signed with the
    /// shared key for the account's user and role; a refusal sets no cookie and returns the API's message; the cookie is read only when no
    /// Authorization header is present; sign-out removes the cookie.
    /// </summary>
    public class ReportPortalSessionTests
    {
        private readonly PortalReportServiceFake _service = new();

        [Fact]
        public async Task SignInAsync_AcceptedCredentials_SetsAStrictHttpOnlyCookieAndPassesTheCredentials()
        {
            var context = new DefaultHttpContext();

            string? message = await _service.Session().SignInAsync(new ReportPortalLoginForm { Email = "admin@example.org", Password = "Secret#123" }, context.Response);

            Assert.Null(message);
            string cookie = context.Response.Headers.SetCookie.ToString();
            Assert.StartsWith(ReportPortalPaths.TokenCookie + "=", cookie, StringComparison.Ordinal);
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(_service.ReceivedSignIn);
            Assert.Equal("admin@example.org", _service.ReceivedSignIn.Email);
        }

        [Fact]
        public async Task SignInAsync_RefusedCredentials_SetsNoCookieAndReturnsTheApiMessage()
        {
            _service.SignInAnswer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ReportMessages.PortalInvalidCredentials };
            var context = new DefaultHttpContext();

            string? message = await _service.Session().SignInAsync(new ReportPortalLoginForm { Email = "admin@example.org", Password = "wrong" }, context.Response);

            Assert.Equal(ReportMessages.PortalInvalidCredentials, message);
            Assert.Empty(context.Response.Headers.SetCookie.ToString());
        }

        [Fact]
        public async Task CreateToken_Account_IsSignedWithTheSharedKeyAndCarriesTheUserAndRole()
        {
            string token = _service.Session().CreateToken(PortalReportServiceFake.Account, DateTime.UtcNow.AddMinutes(5));

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(PortalReportServiceFake.Jwt.SecurityKey!)),
                ValidIssuer = PortalReportServiceFake.Jwt.Issuer,
                ValidAudience = PortalReportServiceFake.Jwt.Audience,
            });

            Assert.True(validation.IsValid);
            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(7, user.UserId);
            Assert.Equal(2, user.RoleId);
            Assert.Equal(0, user.DioceseId);
        }

        [Fact]
        public void ReadCookieToken_CookieWithoutAuthorizationHeader_ReturnsTheCookie()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Cookie = ReportPortalPaths.TokenCookie + "=abc";

            Assert.Equal("abc", ReportPortalSession.ReadCookieToken(context.Request));
        }

        [Fact]
        public void ReadCookieToken_AuthorizationHeaderPresent_IgnoresTheCookie()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Cookie = ReportPortalPaths.TokenCookie + "=abc";
            context.Request.Headers.Authorization = "Bearer xyz";

            Assert.Null(ReportPortalSession.ReadCookieToken(context.Request));
        }

        [Theory]
        [InlineData("same-origin", true)]
        [InlineData("none", true)]
        [InlineData("same-site", false)]
        [InlineData("cross-site", false)]
        public void ReadCookieToken_FetchSite_AcceptsTheCookieOnlyFromTheSameOrigin(string fetchSite, bool accepted)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Cookie = ReportPortalPaths.TokenCookie + "=abc";
            context.Request.Headers[ReportPortalSession.FetchSiteHeader] = fetchSite;

            Assert.Equal(accepted ? "abc" : null, ReportPortalSession.ReadCookieToken(context.Request));
        }

        [Fact]
        public void ReadCookieToken_NoCookie_ReturnsNull()
        {
            Assert.Null(ReportPortalSession.ReadCookieToken(new DefaultHttpContext().Request));
        }

        [Fact]
        public void SignOut_Always_ExpiresTheCookieAndReturnsTheSignInPage()
        {
            var context = new DefaultHttpContext();

            string path = ReportPortalSession.SignOut(context.Response);

            Assert.Equal(ReportPortalPaths.LoginFromPage, path);
            Assert.Contains(ReportPortalPaths.TokenCookie + "=;", context.Response.Headers.SetCookie.ToString(), StringComparison.Ordinal);
        }
    }
}
