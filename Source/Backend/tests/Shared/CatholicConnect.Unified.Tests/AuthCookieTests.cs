namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="AuthCookie"/>: the token is read from the cookie only without an Authorization header, a request that changes data needs the matching CSRF
    /// header (refusal cases: none, wrong, other length), Issue writes two HttpOnly Secure cookies and returns the CSRF value, Clear deletes both, and the mode header.
    /// </summary>
    public class AuthCookieTests
    {
        /// <summary>
        /// Builds a request with the given method, cookies and headers.
        /// </summary>
        /// <param name="method">The HTTP method.</param>
        /// <param name="cookie">The Cookie header, or null.</param>
        /// <param name="csrf">The X-CSRF-Token header, or null.</param>
        /// <param name="authorization">The Authorization header, or null.</param>
        /// <returns>The request.</returns>
        private static HttpRequest Request(string method, string? cookie, string? csrf = null, string? authorization = null)
        {
            var context = new DefaultHttpContext();
            context.Request.Method = method;
            if (cookie is not null)
            {
                context.Request.Headers.Cookie = cookie;
            }

            if (csrf is not null)
            {
                context.Request.Headers[AuthCookie.CsrfHeader] = csrf;
            }

            if (authorization is not null)
            {
                context.Request.Headers.Authorization = authorization;
            }

            return context.Request;
        }

        private const string Both = AuthCookie.TokenCookieName + "=jwt-value; " + AuthCookie.CsrfCookieName + "=csrf-value";

        [Fact]
        public void ReadToken_Get_TakesTheCookie()
        {
            Assert.Equal("jwt-value", AuthCookie.ReadToken(Request("GET", Both)));
        }

        [Fact]
        public void ReadToken_AuthorizationHeader_Wins()
        {
            Assert.Null(AuthCookie.ReadToken(Request("GET", Both, authorization: "Bearer other")));
        }

        [Fact]
        public void ReadToken_NoCookie_IsNull()
        {
            Assert.Null(AuthCookie.ReadToken(Request("GET", null)));
        }

        [Fact]
        public void ReadToken_PostWithMatchingCsrf_TakesTheCookie()
        {
            Assert.Equal("jwt-value", AuthCookie.ReadToken(Request("POST", Both, "csrf-value")));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("csrf-other")]
        [InlineData("short")]
        public void ReadToken_PostWithoutMatchingCsrf_IsRefused(string? csrf)
        {
            Assert.Null(AuthCookie.ReadToken(Request("POST", Both, csrf)));
        }

        [Fact]
        public void ReadToken_DeleteWithoutCsrfCookie_IsRefused()
        {
            Assert.Null(AuthCookie.ReadToken(Request("DELETE", AuthCookie.TokenCookieName + "=jwt-value", "csrf-value")));
        }

        [Fact]
        public void Issue_SetsTwoHttpOnlySecureCookies_AndReturnsTheCsrfValue()
        {
            var context = new DefaultHttpContext();

            string csrf = AuthCookie.Issue(context.Response, "jwt-value", DateTime.UtcNow.AddHours(2), SameSiteMode.Strict);

            string[] cookies = [.. context.Response.Headers.SetCookie.Select(value => value ?? string.Empty)];
            Assert.False(string.IsNullOrEmpty(csrf));
            Assert.Contains(cookies, value => value.StartsWith(AuthCookie.TokenCookieName + "=jwt-value", StringComparison.Ordinal) && value.Contains("httponly", StringComparison.OrdinalIgnoreCase) && value.Contains("secure", StringComparison.OrdinalIgnoreCase) && value.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(cookies, value => value.StartsWith(AuthCookie.CsrfCookieName + "=" + csrf, StringComparison.Ordinal) && value.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void Issue_GivesANewCsrfValueEachTime()
        {
            var context = new DefaultHttpContext();
            Assert.NotEqual(AuthCookie.Issue(context.Response, "a", DateTime.UtcNow, SameSiteMode.Strict), AuthCookie.Issue(context.Response, "a", DateTime.UtcNow, SameSiteMode.Strict));
        }

        [Fact]
        public void Clear_DeletesBothCookies()
        {
            var context = new DefaultHttpContext();

            AuthCookie.Clear(context.Response, SameSiteMode.Strict);

            string[] cookies = [.. context.Response.Headers.SetCookie.Select(value => value ?? string.Empty)];
            Assert.Contains(cookies, value => value.StartsWith(AuthCookie.TokenCookieName + "=;", StringComparison.Ordinal) && value.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(cookies, value => value.StartsWith(AuthCookie.CsrfCookieName + "=;", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("cookie", true)]
        [InlineData("COOKIE", true)]
        [InlineData("bearer", false)]
        [InlineData(null, false)]
        public void WantsCookie_ReadsTheModeHeader(string? mode, bool expected)
        {
            var context = new DefaultHttpContext();
            if (mode is not null)
            {
                context.Request.Headers[AuthCookie.ModeHeader] = mode;
            }

            Assert.Equal(expected, AuthCookie.WantsCookie(context.Request));
        }
    }
}
