namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Reads the Diocese portal's HttpOnly sign-in cookie for the JWT bearer handler, so the report viewer and designer of the Diocese app work without a token in the
    /// browser. The Report API is self-contained (no CatholicConnect.Unified), so this is its copy of CatholicConnect.Unified.AuthCookie.ReadToken: the names and the
    /// rules must stay the same. A request with an Authorization header (the Parish app, Swagger) is handled exactly as before.
    /// </summary>
    public static class AuthCookieReader
    {
        /// <summary>The name of the HttpOnly cookie that carries the access token (CatholicConnect.Unified.AuthCookie.TokenCookieName).</summary>
        public const string TokenCookieName = "cc_diocese_auth";

        /// <summary>The name of the HttpOnly cookie that carries the CSRF value of the session (CatholicConnect.Unified.AuthCookie.CsrfCookieName).</summary>
        public const string CsrfCookieName = "cc_diocese_csrf";

        /// <summary>The request header that carries the CSRF value on a request that changes data (CatholicConnect.Unified.AuthCookie.CsrfHeader).</summary>
        public const string CsrfHeader = "X-CSRF-Token";

        /// <summary>
        /// Takes the token from the sign-in cookie when the request carries no Authorization header; a request that changes data (any method but GET, HEAD and
        /// OPTIONS) must also send the CSRF value of the session in X-CSRF-Token, compared in constant time with the CSRF cookie, or the cookie is ignored (401).
        /// </summary>
        /// <param name="context">The message being authenticated.</param>
        /// <returns>A completed task.</returns>
        public static Task OnMessageReceivedAsync(MessageReceivedContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            HttpRequest request = context.Request;
            if (context.Token is not null || request.Headers.Authorization.Count > 0 || !request.Cookies.TryGetValue(TokenCookieName, out string? token) || string.IsNullOrEmpty(token))
            {
                return Task.CompletedTask;
            }

            bool safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method);
            string sent = request.Headers[CsrfHeader].ToString();
            bool matches = request.Cookies.TryGetValue(CsrfCookieName, out string? expected) && !string.IsNullOrEmpty(expected) && sent.Length == expected.Length
                && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(expected));
            if (safe || matches)
            {
                context.Token = token;
            }

            return Task.CompletedTask;
        }
    }
}
