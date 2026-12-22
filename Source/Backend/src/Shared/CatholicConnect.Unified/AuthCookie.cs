namespace CatholicConnect.Unified
{
    /// <summary>
    /// The sign-in cookie of the Diocese portal (QA finding: the token was kept in the browser's localStorage, where a script could read it). The Diocese API puts the
    /// access token in an HttpOnly cookie when the app asks for it (header X-Auth-Mode: cookie), together with a second HttpOnly cookie holding a CSRF value that is also
    /// returned in the answer. The APIs the Diocese app calls (Diocese, AI Assistant; Report keeps its own copy) read the token from the cookie only when the request has
    /// no Authorization header, and a request that changes data must send the CSRF value back in the X-CSRF-Token header. Opt-in: a host that never calls
    /// <see cref="ReadToken"/> is not affected, and every caller that sends the bearer header (the other portals, Swagger, scripts) works as before.
    /// </summary>
    public static class AuthCookie
    {
        /// <summary>The name of the HttpOnly cookie that carries the access token.</summary>
        public const string TokenCookieName = "cc_diocese_auth";

        /// <summary>The name of the HttpOnly cookie that carries the CSRF value of the session.</summary>
        public const string CsrfCookieName = "cc_diocese_csrf";

        /// <summary>The request header with which the app asks for the cookie instead of a token in the answer.</summary>
        public const string ModeHeader = "X-Auth-Mode";

        /// <summary>The value of <see cref="ModeHeader"/> that asks for the cookie.</summary>
        public const string ModeCookie = "cookie";

        /// <summary>The request header that carries the CSRF value on a request that changes data.</summary>
        public const string CsrfHeader = "X-CSRF-Token";

        /// <summary>The number of random bytes of a CSRF value (256 bits).</summary>
        public const int CsrfBytes = 32;

        /// <summary>
        /// Tells whether the caller asked for the sign-in cookie (header X-Auth-Mode: cookie).
        /// </summary>
        /// <param name="request">The current request.</param>
        /// <returns>True when the token is to be set as a cookie and left out of the answer.</returns>
        public static bool WantsCookie(HttpRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            return string.Equals(request.Headers[ModeHeader].ToString(), ModeCookie, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Reads the access token from the sign-in cookie for the JWT bearer handler. Nothing is read when the request carries an Authorization header (the header
        /// wins, so the other portals are unchanged) or no cookie. A request that changes data (any method but GET, HEAD and OPTIONS) must send the CSRF value of the
        /// session in X-CSRF-Token, compared in constant time with the CSRF cookie; without it the cookie is ignored and the request is answered as anonymous (401).
        /// </summary>
        /// <param name="request">The current request.</param>
        /// <returns>The token to validate, or null when the cookie is not to be used.</returns>
        public static string? ReadToken(HttpRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.Headers.Authorization.Count > 0 || !request.Cookies.TryGetValue(TokenCookieName, out string? token) || string.IsNullOrEmpty(token))
            {
                return null;
            }

            if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
            {
                return token;
            }

            string sent = request.Headers[CsrfHeader].ToString();
            bool matches = request.Cookies.TryGetValue(CsrfCookieName, out string? expected) && !string.IsNullOrEmpty(expected) && sent.Length == expected.Length
                && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(expected));
            return matches ? token : null;
        }

        /// <summary>
        /// Sets the two cookies of a new session on the answer: the access token and a new random CSRF value, both HttpOnly and Secure, on the whole host (path /, so
        /// every service behind the gateway receives them), expiring with the token.
        /// </summary>
        /// <param name="response">The answer of the sign-in.</param>
        /// <param name="token">The access token (JWT).</param>
        /// <param name="expiresAtUtc">When the token stops being valid (UTC).</param>
        /// <param name="sameSite">Strict in every deployed environment; None only where the app and the API differ in scheme (local development over http).</param>
        /// <returns>The CSRF value, which the app sends back in X-CSRF-Token on every request that changes data.</returns>
        public static string Issue(HttpResponse response, string token, DateTime expiresAtUtc, SameSiteMode sameSite)
        {
            ArgumentNullException.ThrowIfNull(response);
            string csrf = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(CsrfBytes));
            var options = new CookieOptions { HttpOnly = true, Secure = true, SameSite = sameSite, Path = "/", Expires = new DateTimeOffset(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc)), IsEssential = true };
            response.Cookies.Append(TokenCookieName, token, options);
            response.Cookies.Append(CsrfCookieName, csrf, options);
            return csrf;
        }

        /// <summary>
        /// Removes the two cookies of the session (sign-out).
        /// </summary>
        /// <param name="response">The answer of the sign-out.</param>
        /// <param name="sameSite">The same mode the cookies were set with.</param>
        public static void Clear(HttpResponse response, SameSiteMode sameSite)
        {
            ArgumentNullException.ThrowIfNull(response);
            var options = new CookieOptions { HttpOnly = true, Secure = true, SameSite = sameSite, Path = "/", IsEssential = true };
            response.Cookies.Delete(TokenCookieName, options);
            response.Cookies.Delete(CsrfCookieName, options);
        }
    }
}
