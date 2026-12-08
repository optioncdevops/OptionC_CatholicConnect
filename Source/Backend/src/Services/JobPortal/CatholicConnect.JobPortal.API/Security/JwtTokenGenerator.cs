namespace CatholicConnect.JobPortal.API.Security
{
    /// <summary>
    /// Issues the Job Portal access token with the shared JWTSetting of this service (issuer CatholicConnect, audience CatholicConnect.JobPortal, decision JP-D8),
    /// so a token of another service is never accepted here and a Job Portal token is never accepted elsewhere.
    /// </summary>
    public sealed class JwtTokenGenerator(IOptions<JWTSetting> options): IJwtTokenGenerator
    {
        /// <summary>
        /// Creates a signed token for a Job Portal account that ends with the session the account belongs to.
        /// </summary>
        /// <remarks>
        /// Lifetime: the token expires JWTSetting.AccessTokenMinutes after the account's SessionStartedAt (the last CFR launch of the e-mail), never later, so
        /// switching the account (Choose Your Account) never extends a session; a session that has no start or has already ended gives no token.
        /// Claims: UserId = the Job Portal account id, UserName and Email = the e-mail CFR proved, the names and PortalRole. The source role and the places are
        /// not put in the token (security review of JP0): the services re-read the account by its id (usp_Account_Manage ActionId 2) whenever they need them.
        /// SignInMethod = how the session was opened (JobPortalSignInMethod): a password session may not switch to the other accounts of the e-mail (JP0b review).
        /// </remarks>
        /// <param name="account">The account the token is issued for.</param>
        /// <param name="method">How the session was opened (CFR launch or password).</param>
        /// <returns>The token and when it expires (UTC), or null when the session has no start or has ended.</returns>
        /// <exception cref="InvalidOperationException">The JWT security key is not configured.</exception>
        public TokenResult? CreateToken(AccountResult account, JobPortalSignInMethod method)
        {
            ArgumentNullException.ThrowIfNull(account);
            var setting = options.Value;
            if (string.IsNullOrWhiteSpace(setting.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            if (account.SessionStartedAt is null)
            {
                return null;
            }

            var expiresAt = ConversionHelper.ToUtc(account.SessionStartedAt.Value).AddMinutes(setting.AccessTokenMinutes);
            if (expiresAt <= DateTime.UtcNow)
            {
                return null;
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = setting.Issuer,
                Audience = setting.Audience,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SecurityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(
                [
                    new Claim(SessionField.UserId, ConversionHelper.ToText(account.AccountId)),
                    new Claim(SessionField.UserName, account.Email),
                    new Claim(SessionField.Email, account.Email),
                    new Claim(SessionField.FirstName, account.FirstName),
                    new Claim(SessionField.LastName, account.LastName),
                    new Claim(SessionField.PortalRole, ConversionHelper.ToText(account.PortalRole)),
                    new Claim(SessionField.SignInMethod, ConversionHelper.ToText((int)method))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
