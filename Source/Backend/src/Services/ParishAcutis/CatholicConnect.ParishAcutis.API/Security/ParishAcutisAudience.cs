namespace CatholicConnect.ParishAcutis.API.Security
{
    /// <summary>
    /// The audience rule of the ParishAcutis API (the same rule as the Congregation API, .claude/architecture/Platform/backend.md 2.5): the service issues its own
    /// tokens with its own audience, JWTSetting:Audience = the shared audience plus Suffix (CatholicConnect.Clients.ParishAcutis). Every other service validates its
    /// own audience and refuses an Acutis token; this service validates its own audience (AddAuthenticationSetup) and refuses a token of any other portal, even one
    /// signed with the same key that carries the same UserId and RoleId. The host does not start when the audience is missing or is not an Acutis audience.
    /// </summary>
    public static class ParishAcutisAudience
    {
        /// <summary>The ending every JWTSetting:Audience of the ParishAcutis API must have.</summary>
        public const string Suffix = ".ParishAcutis";

        /// <summary>
        /// Refuses to start the host unless JWTSetting:Audience is set and ends with Suffix.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep a token of another portal out of every ParishAcutis endpoint (including Lookup) and an Acutis token out of the other services.
        /// Request Flow: Program -> AddParishAcutisAudienceCheck() (before AddAuthenticationSetup).
        /// Validation Details: The JWTSetting section must exist with an audience ending with ".ParishAcutis" (ordinal comparison).
        /// Business Logic: None beyond the check.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">JWTSetting:Audience is missing or is not an Acutis audience.</exception>
        public static IServiceCollection AddParishAcutisAudienceCheck(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();
            if (settings is null || string.IsNullOrWhiteSpace(settings.Audience) || !settings.Audience.EndsWith(Suffix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(ParishAcutisMessages.JwtAudienceMissing);
            }

            return services;
        }
    }
}
