namespace CatholicConnect.Congregation.API.Security
{
    /// <summary>
    /// The audience rule of the Congregation API (.claude/architecture/Platform/backend.md 2.5): the Congregation service issues its own tokens with its own audience,
    /// JWTSetting:Audience = the shared audience plus Suffix (CatholicConnect.Clients.Congregation). Every other service validates the shared audience and refuses a
    /// congregation token; this service validates its own audience (AddAuthenticationSetup) and refuses every staff token. The host does not start when the audience is
    /// missing or is not a congregation audience, because then the default scheme would accept staff tokens.
    /// </summary>
    public static class CongregationAudience
    {
        /// <summary>The ending every JWTSetting:Audience of the Congregation API must have.</summary>
        public const string Suffix = ".Congregation";

        /// <summary>
        /// Refuses to start the host unless JWTSetting:Audience is set and ends with Suffix.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep a congregation token out of every staff endpoint and a staff token out of this service.
        /// Request Flow: Program -> AddCongregationAudienceCheck() (before AddAuthenticationSetup).
        /// Validation Details: The JWTSetting section must exist with an audience ending with ".Congregation" (ordinal comparison).
        /// Business Logic: None beyond the check.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">JWTSetting:Audience is missing or is not a congregation audience.</exception>
        public static IServiceCollection AddCongregationAudienceCheck(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();
            if (settings is null || string.IsNullOrWhiteSpace(settings.Audience) || !settings.Audience.EndsWith(Suffix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(CongregationMessages.JwtAudienceMissing);
            }

            return services;
        }
    }
}
