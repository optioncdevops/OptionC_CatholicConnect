namespace CatholicConnect.AIAssistant.API.Security
{
    /// <summary>
    /// The audience rule of the AIAssistant API. The service serves two kinds of signed-in user: the Diocese and Parish portals (audience CatholicConnect.Clients, the chat) and
    /// the Acutis staff (audience CatholicConnect.Clients.ParishAcutis, the management pages). JWTSetting:Audience is the portal audience and
    /// JWTSetting:AdditionalAudiences must carry the Acutis audience; a token of any other audience is refused. The pages of the Acutis portal additionally require an Acutis
    /// token (StaffAccessFilter), because the staff rights are looked up by user id in ParishAcutis tables and a portal user id is a different number space.
    /// </summary>
    public static class AIAssistantAudience
    {
        /// <summary>The ending of the Acutis staff audience (the same suffix the ParishAcutis service puts on its tokens).</summary>
        public const string StaffSuffix = ".ParishAcutis";

        /// <summary>
        /// Makes the JWT bearer scheme accept the portal audience and every additional audience, and refuses to start the host unless an Acutis audience is among them.
        /// </summary>
        /// <remarks>
        /// Purpose: Let both kinds of user reach this service while a token of any other portal (Congregation, Donor, Participant) stays refused.
        /// Request Flow: Program -> AddAIAssistantAudiences() (after AddAuthenticationSetup).
        /// Validation Details: JWTSetting:Audience must be set; JWTSetting:AdditionalAudiences must contain an audience ending with ".ParishAcutis" (ordinal comparison).
        /// Business Logic: Adds the audiences to TokenValidationParameters.ValidAudiences of the default scheme; ValidAudience stays as AddAuthenticationSetup set it.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">The audience is missing, or no Acutis audience is accepted.</exception>
        public static IServiceCollection AddAIAssistantAudiences(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var section = configuration.GetSection(ConfigSection.JWTSetting);
            string? portalAudience = section[nameof(JWTSetting.Audience)];
            string[] additional = section.GetSection(AdditionalAudiencesKey).Get<string[]>() ?? [];
            if (string.IsNullOrWhiteSpace(portalAudience) || !additional.Any(audience => audience.EndsWith(StaffSuffix, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(AIAssistantMessages.AudienceSettingMissing);
            }

            string[] accepted = [.. new[] { portalAudience }.Concat(additional).Where(audience => !string.IsNullOrWhiteSpace(audience)).Distinct(StringComparer.Ordinal)];
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.TokenValidationParameters.ValidAudiences = accepted);
            return services;
        }

        /// <summary>The configuration key (inside JWTSetting) of the extra audiences the service accepts.</summary>
        public const string AdditionalAudiencesKey = "AdditionalAudiences";
    }
}
