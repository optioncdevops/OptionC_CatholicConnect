namespace CatholicConnect.Diocese.API.Security
{
    /// <summary>
    /// Signs the tokens the Diocese service presents to the legacy OptionC Diocese API (owner decision O9). The legacy API validates only the
    /// signing key (HMAC SHA-256 over the ASCII bytes of its JWTSetting:SecurityKey; no issuer, no audience, no clock skew) and reads four
    /// claims through its ClientInfoMiddleware: DioceseID (the scope of 76 of its queries), UserId and SiteLoginID (its audit columns) and OrgId.
    /// No "sub" claim is written: the legacy middleware would read it as an encrypted user id and refuse the call.
    /// </summary>
    public sealed class LegacyDioceseTokenGenerator(IOptions<LegacyDioceseApiSetting> options): ILegacyDioceseTokenGenerator
    {
        /// <summary>Claim of the legacy user id (legacy Constant.SessionField.UserId).</summary>
        private const string UserIdClaim = "UserId";

        /// <summary>Claim of the legacy site login id (legacy Constant.SessionField.SiteLoginID).</summary>
        private const string SiteLoginIdClaim = "SiteLoginID";

        /// <summary>Claim of the legacy diocese id (legacy Constant.SessionField.DioceseID).</summary>
        private const string DioceseIdClaim = "DioceseID";

        /// <summary>Claim of the legacy organization id (legacy Constant.SessionField.OrgId); carries the legacy diocese id (owner decision O15).</summary>
        private const string OrgIdClaim = "OrgId";

        /// <summary>
        /// Creates a legacy token for one legacy diocese and user, valid for LegacyDioceseApi:TokenMinutes.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the Diocese service call the legacy API as the diocese's legacy user without a password.
        /// Request Flow: LegacyDioceseForwarder.ForwardAsync() -> LegacyDioceseTokenGenerator.CreateToken().
        /// Business Logic: The legacy user id is written as both UserId and SiteLoginID, as the legacy sign-in does for a user without a separate
        /// site login. OrgId carries the legacy diocese id: the legacy API reads OrgId only in its Menu controller, as a fallback diocese id, and
        /// that controller is not on the allow-list (owner decision O15, which dropped the separate legacy organization id). The token is created
        /// for one call and never sent to the browser.
        /// </remarks>
        /// <param name="link">The legacy identity of the call: the diocese's legacy diocese and the signed-in account's own legacy login (owner decision O17).</param>
        /// <returns>The signed token text.</returns>
        /// <exception cref="InvalidOperationException">LegacyDioceseApi:SigningKey is empty.</exception>
        public string CreateToken(LegacyDioceseLinkResult link)
        {
            ArgumentNullException.ThrowIfNull(link);
            var setting = options.Value;
            if (string.IsNullOrEmpty(setting.SigningKey))
            {
                throw new InvalidOperationException(DioceseLogMessages.LegacySigningKeyMissing);
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Expires = DateTime.UtcNow.AddMinutes(setting.TokenMinutes),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SigningKey)), SecurityAlgorithms.HmacSha256),
                Claims = new Dictionary<string, object>
                {
                    [UserIdClaim] = link.LegacySiteLoginId.GetValueOrDefault(),
                    [SiteLoginIdClaim] = link.LegacySiteLoginId.GetValueOrDefault(),
                    [DioceseIdClaim] = link.LegacyDioceseId,
                    [OrgIdClaim] = link.LegacyDioceseId
                }
            };
            return new JsonWebTokenHandler().CreateToken(descriptor);
        }
    }
}
