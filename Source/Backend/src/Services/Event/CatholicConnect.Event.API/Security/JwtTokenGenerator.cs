namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// Signs the access tokens of the Event portal (decision EV2 of Doc/Migration/Event/README.md). It uses the shared JWTSetting
    /// section (key, issuer, audience), so every Catholic Connect service accepts the token; the claim names are Constant.SessionField.
    /// It lives in the API project because JWTSetting belongs to CatholicConnect.Core; the Application layer uses it through IJwtTokenGenerator.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options): IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an access token for a signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the bearer token after a sign-in or a role switch.
        /// Request Flow: AuthenticationService.SignInAsync() / SwitchRoleAsync() -> JwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the account state and the role.
        /// Business Logic: Writes the claims jti (a new id per token, for the Sign Out deny list), UserId, UserName (the e-mail), Email, FirstName, LastName, RoleId, DioceseId and ParishId; signs them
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

            var issuedAt = DateTime.UtcNow;
            var expiresAt = issuedAt.AddMinutes(setting.AccessTokenMinutes);
            var descriptor = new SecurityTokenDescriptor
            {
                IssuedAt = issuedAt,
                Issuer = setting.Issuer,
                Audience = setting.Audience,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SecurityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(
                [
                    new Claim(Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                    new Claim(SessionField.UserId, ConversionHelper.ToText(account.UserId)),
                    new Claim(SessionField.UserName, account.Email),
                    new Claim(SessionField.Email, account.Email),
                    new Claim(SessionField.FirstName, account.FirstName),
                    new Claim(SessionField.LastName, account.LastName),
                    new Claim(SessionField.RoleId, ConversionHelper.ToText(account.RoleId)),
                    new Claim(SessionField.DioceseId, ConversionHelper.ToText(account.DioceseId)),
                    new Claim(SessionField.ParishId, ConversionHelper.ToText(account.ParishId))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
