namespace CatholicConnect.Seminary.API.Security
{
    /// <summary>
    /// The audience rule of the Seminary API (the Congregation pattern, .claude/architecture/Platform/backend.md 2.5): the Seminary service issues its own tokens with its own
    /// audience, JWTSetting:Audience = the shared audience plus Suffix (CatholicConnect.Clients.Seminary). Every other service validates its own audience and refuses a
    /// Seminary Portal token; this service validates its own audience (AddAuthenticationSetup) and refuses every other token. The host does not start when the audience is
    /// missing or is not a Seminary Portal audience, because then the default scheme would accept tokens of other portals.
    /// </summary>
    public static class SeminaryAudience
    {
        /// <summary>The ending every JWTSetting:Audience of the Seminary API must have.</summary>
        public const string Suffix = ".Seminary";

        /// <summary>
        /// Refuses to start the host unless JWTSetting:Audience is set and ends with Suffix.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep a Seminary Portal token out of every other service and every other token out of this service.
        /// Request Flow: Program -> AddSeminaryAudienceCheck() (before AddAuthenticationSetup).
        /// Validation Details: The JWTSetting section must exist with an audience ending with ".Seminary" (ordinal comparison).
        /// Business Logic: None beyond the check.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">JWTSetting:Audience is missing or is not a Seminary Portal audience.</exception>
        public static IServiceCollection AddSeminaryAudienceCheck(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();
            if (settings is null || string.IsNullOrWhiteSpace(settings.Audience) || !settings.Audience.EndsWith(Suffix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(SeminaryMessages.JwtAudienceMissing);
            }

            return services;
        }
    }
}
