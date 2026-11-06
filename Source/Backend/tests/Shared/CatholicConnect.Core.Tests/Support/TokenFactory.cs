namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Creates signed JWT access tokens for the authentication tests.
    /// </summary>
    public static class TokenFactory
    {
        /// <summary>A signing key of 40 ASCII characters, long enough for the setup and for HMAC-SHA256.</summary>
        public const string ValidKey = "0123456789-0123456789-0123456789-ABCDEFG";

        /// <summary>A different 40 character key, used to sign tokens the host must reject.</summary>
        public const string OtherKey = "ZYXWVUTSRQ-ZYXWVUTSRQ-ZYXWVUTSRQ-abcdefg";

        /// <summary>
        /// Creates a token signed with HMAC-SHA256 the way the Auth service will sign it.
        /// </summary>
        /// <param name="key">Signing key (ASCII text).</param>
        /// <param name="issuer">Issuer written into the token.</param>
        /// <param name="audience">Audience written into the token.</param>
        /// <param name="notBefore">UTC time from which the token is valid.</param>
        /// <param name="expires">UTC time at which the token expires.</param>
        /// <returns>The compact serialized token.</returns>
        public static string Create(string key, string issuer, string audience, DateTime notBefore, DateTime expires)
        {
            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity([new Claim(SessionField.UserId, "7")]),
                Issuer = issuer,
                Audience = audience,
                NotBefore = notBefore,
                Expires = expires,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(key)), SecurityAlgorithms.HmacSha256)
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }

        /// <summary>
        /// Creates a token that is valid now and for thirty minutes.
        /// </summary>
        /// <param name="key">Signing key (ASCII text).</param>
        /// <param name="issuer">Issuer written into the token.</param>
        /// <param name="audience">Audience written into the token.</param>
        /// <returns>The compact serialized token.</returns>
        public static string CreateValid(string key, string issuer, string audience)
        {
            return Create(key, issuer, audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(30));
        }
    }
}
