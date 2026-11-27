namespace CatholicConnect.Report.API.Security
{
    /// <summary>
    /// The sign-in and sign-out of the Report Portal pages. A sign-in checks an Acutis account through IReportService (SQL Server compares the
    /// password), then signs a token with the shared JWTSetting for that account's user and role and keeps it in an HttpOnly, Secure,
    /// SameSite=Strict cookie. The JWT bearer handler reads that cookie when a request has no Authorization header (AddReportPortalSetup), so
    /// the viewer page and its DXXRDV calls are authenticated, and the report service checks the role's right as usual.
    /// </summary>
    /// <param name="reportService">The report service that checks the credentials.</param>
    /// <param name="jwtOptions">The shared JWT settings (key, issuer, audience).</param>
    /// <param name="portalOptions">The Report Portal settings.</param>
    public sealed class ReportPortalSession(IReportService reportService, IOptions<JWTSetting> jwtOptions, IOptions<ReportPortalSetting> portalOptions)
    {
        /// <summary>
        /// Gets a value indicating whether the Report Portal pages exist on this server.
        /// </summary>
        public bool IsEnabled => portalOptions.Value.Enabled;

        /// <summary>
        /// Checks the credentials and, when they are accepted, sets the token cookie on the response.
        /// </summary>
        /// <param name="form">The e-mail and password typed.</param>
        /// <param name="response">The response that receives the cookie.</param>
        /// <returns>Null when signed in; otherwise the API's message to show on the sign-in page.</returns>
        public async Task<string?> SignInAsync(ReportPortalLoginForm form, HttpResponse response)
        {
            ArgumentNullException.ThrowIfNull(form);
            ArgumentNullException.ThrowIfNull(response);
            var result = await reportService.SignInPortalAsync(new ReportPortalSignInDTO { Email = form.Email ?? string.Empty, Password = form.Password ?? string.Empty });
            if (result.StatusCode != ErrorCodes.Success || result.ResultData is not ReportPortalAccountResult account)
            {
                return result.StatusMessage;
            }

            var expiresAt = DateTime.UtcNow.AddMinutes(portalOptions.Value.SessionMinutes);
            response.Cookies.Append(ReportPortalPaths.TokenCookie, CreateToken(account, expiresAt), new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/", Expires = expiresAt, IsEssential = true });
            return null;
        }

        /// <summary>
        /// Removes the token cookie.
        /// </summary>
        /// <param name="response">The response that clears the cookie.</param>
        /// <returns>The relative path of the sign-in page to redirect to.</returns>
        public static string SignOut(HttpResponse response)
        {
            ArgumentNullException.ThrowIfNull(response);
            response.Cookies.Delete(ReportPortalPaths.TokenCookie, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" });
            return ReportPortalPaths.LoginFromPage;
        }

        /// <summary>
        /// Reads the Report Portal token of a request: the cookie, only when the request has no Authorization header (a bearer header always wins)
        /// and the browser did not send it from another origin. Sec-Fetch-Site "same-site" or "cross-site" is refused, so a page of a sibling
        /// origin (another port or subdomain, which SameSite=Strict still lets through) cannot call the Report API with the cookie;
        /// "same-origin", "none" (a typed address) and a client that sends no Sec-Fetch-Site header are accepted.
        /// </summary>
        /// <param name="request">The HTTP request.</param>
        /// <returns>The token, or null.</returns>
        public static string? ReadCookieToken(HttpRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            string fetchSite = request.Headers[FetchSiteHeader].ToString();
            bool sameOrigin = fetchSite.Length == 0 || string.Equals(fetchSite, FetchSiteSameOrigin, StringComparison.OrdinalIgnoreCase) || string.Equals(fetchSite, FetchSiteNone, StringComparison.OrdinalIgnoreCase);
            return sameOrigin && request.Headers.Authorization.Count == 0 && request.Cookies.TryGetValue(ReportPortalPaths.TokenCookie, out string? token) && !string.IsNullOrWhiteSpace(token) ? token : null;
        }

        /// <summary>The Fetch Metadata header a browser sets with the relation of the requesting page to the target.</summary>
        public const string FetchSiteHeader = "Sec-Fetch-Site";

        /// <summary>Sec-Fetch-Site of a request made by a page of the same origin.</summary>
        public const string FetchSiteSameOrigin = "same-origin";

        /// <summary>Sec-Fetch-Site of a navigation the user started (a typed address or a bookmark).</summary>
        public const string FetchSiteNone = "none";

        /// <summary>
        /// Signs the token of a Report Portal sign-in with the claims UserContextData reads (the same shape the Acutis sign-in issues).
        /// </summary>
        /// <param name="account">The account the token is issued for.</param>
        /// <param name="expiresAt">The expiry (UTC).</param>
        /// <returns>The signed token.</returns>
        /// <exception cref="InvalidOperationException">The JWTSetting key is missing (the host refuses to start in that case already).</exception>
        public string CreateToken(ReportPortalAccountResult account, DateTime expiresAt)
        {
            ArgumentNullException.ThrowIfNull(account);
            var setting = jwtOptions.Value;
            if (string.IsNullOrWhiteSpace(setting.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = setting.Issuer,
                Audience = setting.Audience,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SecurityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(
                [
                    new Claim(SessionField.UserId, ConversionHelper.ToText(account.UserId)),
                    new Claim(SessionField.UserName, account.Email),
                    new Claim(SessionField.Email, account.Email),
                    new Claim(SessionField.FirstName, account.FirstName),
                    new Claim(SessionField.LastName, account.LastName),
                    new Claim(SessionField.RoleId, ConversionHelper.ToText(account.RoleId))
                ])
            };
            return new JsonWebTokenHandler().CreateToken(descriptor);
        }
    }
}
