namespace CatholicConnect.Seminary.API.Security
{
    /// <summary>
    /// Signs the access tokens of the Seminary Portal: the shared JWTSetting key and issuer, the audience of this service (JWTSetting:Audience, which ends with SeminaryAudience.Suffix:
    /// no other service accepts it), the claims of the person in the entered seminary, and no RoleId, DioceseId or ParishId. It lives in the API project because JWTSetting belongs to
    /// CatholicConnect.Core; the Application layer uses it through IJwtTokenGenerator.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options): IJwtTokenGenerator
    {
        /// <summary>
        /// Signs a Seminary Portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the portal token after a sign-in or a seminary choice.
        /// Request Flow: AuthenticationService.SignInAsync() / ChooseSeminaryAsync() -> JwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the account state and the membership.
        /// Business Logic: Writes the claims UserId, UserName and Email (the e-mail), FirstName, LastName, SeminaryId, StaffId and SeminarianId (0 for none) and PortalRole; signs
        /// them with HMAC-SHA256 and the JWTSetting key (ASCII, as the validation), the configured issuer and the configured audience of the Seminary API; valid
        /// JWTSetting.AccessTokenMinutes from now (UTC). The roles and rights are not in the token: they are read from the database on every request.
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry.
        /// </remarks>
        /// <param name="user">The signed-in person in the entered seminary.</param>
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

            var expiresAt = DateTime.UtcNow.AddMinutes(setting.AccessTokenMinutes);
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
                    new Claim(SessionField.SeminaryId, ConversionHelper.ToText(user.SeminaryId)),
                    new Claim(SessionField.StaffId, ConversionHelper.ToText(user.StaffId)),
                    new Claim(SessionField.SeminarianId, ConversionHelper.ToText(user.SeminarianId)),
                    new Claim(SessionField.PortalRole, ConversionHelper.ToText(user.PortalRole))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
