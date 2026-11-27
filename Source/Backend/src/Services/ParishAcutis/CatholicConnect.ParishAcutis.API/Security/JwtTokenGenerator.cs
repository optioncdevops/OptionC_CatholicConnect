namespace CatholicConnect.ParishAcutis.API.Security
{
    /// <summary>
    /// Signs the access tokens of the Acutis portal (decision D-A5 of Doc/Migration/ParishAcutis/README.md). It uses the shared JWTSetting
    /// section: the shared key and issuer and the audience of this service (JWTSetting:Audience, which ends with ParishAcutisAudience.Suffix), so no other portal's
    /// token is accepted here and no other service accepts this token; the claim names are Constant.SessionField.
    /// It lives in the API project because JWTSetting belongs to CatholicConnect.Core; the Application layer uses it through IJwtTokenGenerator.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options): IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an access token for a signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the bearer token after a sign-in.
        /// Request Flow: AuthenticationService.SignInAsync() -> JwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the account state and the role.
        /// Business Logic: Writes the claims UserId, UserName (the e-mail), Email, FirstName, LastName and RoleId (an Acutis account has no diocese claim); signs them
        /// with HMAC-SHA256 and the JWTSetting key (the same ASCII encoding the validation in AddAuthenticationSetup uses), with the configured
        /// issuer and audience; the token is valid for JWTSetting.AccessTokenMinutes from now (UTC).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time.
        /// </remarks>
        /// <param name="account">The account and the role the session works with.</param>
        /// <returns>The signed token and its expiry.</returns>
        /// <exception cref="InvalidOperationException">The JWTSetting key is missing (the host refuses to start in that case already).</exception>
        public TokenResult CreateToken(AccountBaseResult account)
        {
            ArgumentNullException.ThrowIfNull(account);
            var setting = options.Value;
            if (string.IsNullOrWhiteSpace(setting.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            var expiresAt = DateTime.UtcNow.AddMinutes(setting.AccessTokenMinutes);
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
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
