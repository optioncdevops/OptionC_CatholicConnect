namespace CatholicConnect.Institution.API.Security
{
    /// <summary>
    /// Signs the access tokens of the Institution portal: the shared JWTSetting key and issuer, the audience of this service (JWTSetting:Audience, which ends with
    /// InstitutionAudience.Suffix: no other service accepts it), the claims of the account, its institution and its role there, and no RoleId, DioceseId, ParishId or CongregationId.
    /// It lives in the API project because JWTSetting belongs to CatholicConnect.Core; the Application layer uses it through IJwtTokenGenerator. The Choose Your Institution
    /// token (InstitutionId 0) lives InstitutionPortal:ChoiceTokenMinutes only (security review, IN2); a token of one institution lives JWTSetting:AccessTokenMinutes.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options, IOptions<InstitutionPortalSetting> portalOptions): IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an Institution portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the portal token after a sign-in, a CFR launch or Choose Your Institution.
        /// Request Flow: AuthenticationService.StartSessionAsync() -> JwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the account and the institution.
        /// Business Logic: Writes the claims UserId, UserName and Email (the e-mail), FirstName, LastName, InstitutionId (0 = the choice token) and PortalRole (0 = the choice
        /// token); signs them with HMAC-SHA256 and the JWTSetting key (ASCII, as the validation), the configured issuer and the configured audience of the Institution API;
        /// valid JWTSetting.AccessTokenMinutes from now (UTC), or InstitutionPortalSetting.ChoiceTokenMinutes for the choice token (InstitutionId 0).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry.
        /// </remarks>
        /// <param name="user">The signed-in account and its institution.</param>
        /// <returns>The signed token and its expiry.</returns>
        /// <exception cref="InvalidOperationException">The JWTSetting key is missing (the host refuses to start in that case already).</exception>
        public TokenResult CreateToken(SessionUserResult user)
        {
            ArgumentNullException.ThrowIfNull(user);
            var setting = options.Value;
            if (string.IsNullOrWhiteSpace(setting.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            int minutes = user.InstitutionId <= 0 ? portalOptions.Value.ChoiceTokenMinutes : setting.AccessTokenMinutes;
            var expiresAt = DateTime.UtcNow.AddMinutes(minutes);
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = setting.Issuer,
                Audience = setting.Audience,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SecurityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(
                [
                    new Claim(SessionField.UserId, ConversionHelper.ToText(user.UserId)),
                    new Claim(SessionField.UserName, user.Email),
                    new Claim(SessionField.Email, user.Email),
                    new Claim(SessionField.FirstName, user.FirstName),
                    new Claim(SessionField.LastName, user.LastName),
                    new Claim(SessionField.InstitutionId, ConversionHelper.ToText(user.InstitutionId)),
                    new Claim(SessionField.PortalRole, ConversionHelper.ToText(user.RoleId))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
