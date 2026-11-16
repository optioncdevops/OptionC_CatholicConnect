namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// The JWT bearer scheme of the participants of the public portal (decision P5-1 of Event phase 5). The participant token is signed with the shared JWTSetting
    /// key and issuer but carries its own audience (JWTSetting:Audience plus ".Participant"), so the default scheme of every service, which validates the configured
    /// audience, refuses it on every staff endpoint; the participant controllers name this scheme. The Event API does not start without JWTSetting:Audience,
    /// because without it the default scheme would not check the audience.
    /// </summary>
    public static class ParticipantAuthentication
    {
        /// <summary>The name of the scheme, used by [Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)].</summary>
        public const string Scheme = "Participant";

        /// <summary>The suffix added to JWTSetting:Audience to make the participant audience.</summary>
        public const string AudienceSuffix = ".Participant";

        /// <summary>
        /// Registers the Participant JWT bearer scheme next to the default scheme of AddAuthenticationSetup.
        /// </summary>
        /// <remarks>
        /// Purpose: Validate participant tokens on the participant endpoints only.
        /// Request Flow: Program -> AddParticipantAuthentication() (after AddAuthenticationSetup).
        /// Validation Details: The JWTSetting section must exist with a key and an audience; otherwise the host stops at start-up.
        /// Business Logic: Same signing key and issuer as the staff tokens, audience JWTSetting:Audience + AudienceSuffix, no clock skew.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">JWTSetting, its key or its audience is missing.</exception>
        public static IServiceCollection AddParticipantAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();
            if (settings is null || string.IsNullOrWhiteSpace(settings.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            if (string.IsNullOrWhiteSpace(settings.Audience))
            {
                throw new InvalidOperationException(EventMessages.JwtAudienceMissing);
            }

            services.AddAuthentication().AddJwtBearer(Scheme, options =>
            {
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(settings.SecurityKey)),
                    ValidateIssuer = !string.IsNullOrWhiteSpace(settings.Issuer),
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience + AudienceSuffix,
                    ClockSkew = TimeSpan.Zero
                };
            });
            return services;
        }
    }
}
