namespace CatholicConnect.Donor.API.Security
{
    /// <summary>
    /// Signs the access tokens of the Donor app with the JWTSetting section of the Donor API (key, issuer, audience). The Donor audience
    /// (`CatholicConnect.Donor`) is its own (phase 8 security review, 2026-11-19): Donor is a separate system (owner 2026-11-14), so the Donor
    /// API accepts only its own tokens and no other service accepts a Donor token. The claim names are Constant.SessionField. It lives in the
    /// API project because JWTSetting belongs to CatholicConnect.Core; the Application layer uses it through IJwtTokenGenerator.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options): IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an access token for a signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the bearer token after a sign-in, an organisation choice or a role switch.
        /// Request Flow: AuthenticationService.SignInAsync() / SelectOrganizationAsync() / SwitchRoleAsync() -> JwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the account state, the role and the organisation.
        /// Business Logic: Writes the claims UserId, UserName (the e-mail), Email, FirstName, LastName, RoleId and OrganizationId (0 for a
        /// SuperAdmin and for an Admin who still has to choose); signs them with HMAC-SHA256 and the JWTSetting key (the same ASCII encoding the
        /// validation in AddAuthenticationSetup uses), with the configured issuer and audience; the token is valid for
        /// JWTSetting.AccessTokenMinutes from now (UTC).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time.
        /// </remarks>
        /// <param name="account">The account, the role and the organisation the session works with.</param>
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
                    new Claim(SessionField.RoleId, ConversionHelper.ToText(account.RoleId)),
                    new Claim(SessionField.OrganizationId, ConversionHelper.ToText(account.OrganizationId))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
