namespace CatholicConnect.Institution.API.Security
{
    /// <summary>
    /// The audience rule of the Institution API (the Congregation pattern, .claude/architecture/Platform/backend.md 2.5): the Institution service issues its own tokens with its
    /// own audience, JWTSetting:Audience = the shared audience plus Suffix (CatholicConnect.Clients.Institution). Every other service validates its own audience and refuses an
    /// institution token; this service validates its own audience (AddAuthenticationSetup) and refuses every staff and congregation token. The host does not start when the
    /// audience is missing or is not an institution audience, because then the default scheme would accept other portals' tokens.
    /// </summary>
    public static class InstitutionAudience
    {
        /// <summary>The ending every JWTSetting:Audience of the Institution API must have.</summary>
        public const string Suffix = ".Institution";

        /// <summary>
        /// Refuses to start the host unless JWTSetting:Audience is set and ends with Suffix.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep an institution token out of every other service and every other token out of this service.
        /// Request Flow: Program -> AddInstitutionAudienceCheck() (before AddAuthenticationSetup).
        /// Validation Details: The JWTSetting section must exist with an audience ending with ".Institution" (ordinal comparison).
        /// Business Logic: None beyond the check.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">JWTSetting:Audience is missing or is not an institution audience.</exception>
        public static IServiceCollection AddInstitutionAudienceCheck(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();
            if (settings is null || string.IsNullOrWhiteSpace(settings.Audience) || !settings.Audience.EndsWith(Suffix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(InstitutionMessages.JwtAudienceMissing);
            }

            return services;
        }
    }
}
