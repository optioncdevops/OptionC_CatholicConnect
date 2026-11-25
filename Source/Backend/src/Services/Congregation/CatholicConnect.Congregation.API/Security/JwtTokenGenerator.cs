namespace CatholicConnect.Congregation.API.Security
{
    /// <summary>
    /// Signs the access tokens of the Congregation portal: the shared JWTSetting key and issuer, the audience of this service (JWTSetting:Audience, which ends with CongregationAudience.Suffix: no other service accepts it), the claims of
    /// the account's congregation, province, house and portal role, and no RoleId, DioceseId or ParishId. It lives in the API project because JWTSetting belongs to
    /// CatholicConnect.Core; the Application layer uses it through IJwtTokenGenerator.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options): IJwtTokenGenerator
    {
        /// <summary>
        /// Signs a Congregation portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the portal token after a sign-in.
        /// Request Flow: AuthenticationService.SignInAsync() -> JwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password and the account state.
        /// Business Logic: Writes the claims UserId, UserName and Email (the e-mail), FirstName, LastName, CongregationId, ProvinceId (0 for none), HouseId (0 for none) and
        /// PortalRole; signs them with HMAC-SHA256 and the JWTSetting key (ASCII, as the validation), the configured issuer and the configured audience of the Congregation API; valid
        /// JWTSetting.AccessTokenMinutes from now (UTC).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry.
        /// </remarks>
        /// <param name="account">The signed-in account.</param>
        /// <returns>The signed token and its expiry.</returns>
        /// <exception cref="InvalidOperationException">The JWTSetting key is missing (the host refuses to start in that case already).</exception>
        public TokenResult CreateToken(AccountResult account)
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
                    new Claim(SessionField.CongregationId, ConversionHelper.ToText(account.CongregationId)),
                    new Claim(SessionField.ProvinceId, ConversionHelper.ToText(account.ProvinceId ?? 0)),
                    new Claim(SessionField.HouseId, ConversionHelper.ToText(account.HouseId ?? 0)),
                    new Claim(SessionField.PortalRole, ConversionHelper.ToText(account.Role))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
