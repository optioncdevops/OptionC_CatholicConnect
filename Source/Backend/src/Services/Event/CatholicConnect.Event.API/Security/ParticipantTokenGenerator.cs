namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// Signs the access tokens of the participants of the public portal (decision P5-1): the shared JWTSetting key and issuer, the participant audience
    /// (ParticipantAuthentication.AudienceSuffix), and no role, parish or diocese claim. It lives in the API project because JWTSetting belongs to
    /// CatholicConnect.Core; the Application layer uses it through IParticipantTokenGenerator.
    /// </summary>
    public sealed class ParticipantTokenGenerator(IOptions<JWTSetting> options): IParticipantTokenGenerator
    {
        /// <summary>
        /// Signs a participant access token.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the participant token after a sign-up or a sign-in.
        /// Request Flow: ParticipantAccountService.SignUpAsync() / SignInAsync() -> ParticipantTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the account.
        /// Business Logic: Writes the claims UserId (the participant), UserName and Email (the e-mail), FirstName and LastName; signs them with HMAC-SHA256 and the
        /// JWTSetting key (ASCII, as the validation), the configured issuer and the participant audience; valid JWTSetting.AccessTokenMinutes from now (UTC).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry.
        /// </remarks>
        /// <param name="participant">The participant.</param>
        /// <returns>The signed token and its expiry.</returns>
        /// <exception cref="InvalidOperationException">The JWTSetting key is missing (the host refuses to start in that case already).</exception>
        public TokenResult CreateToken(ParticipantAccountResult participant)
        {
            ArgumentNullException.ThrowIfNull(participant);
            var setting = options.Value;
            if (string.IsNullOrWhiteSpace(setting.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            var expiresAt = DateTime.UtcNow.AddMinutes(setting.AccessTokenMinutes);
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = setting.Issuer,
                Audience = setting.Audience + ParticipantAuthentication.AudienceSuffix,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SecurityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(
                [
                    new Claim(Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                    new Claim(SessionField.UserId, ConversionHelper.ToText(participant.Id)),
                    new Claim(SessionField.UserName, participant.Email),
                    new Claim(SessionField.Email, participant.Email),
                    new Claim(SessionField.FirstName, participant.FirstName),
                    new Claim(SessionField.LastName, participant.LastName)
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }
}
