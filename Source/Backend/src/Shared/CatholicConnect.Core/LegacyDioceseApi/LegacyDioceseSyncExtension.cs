namespace CatholicConnect.Core.LegacyDioceseApi
{
    /// <summary>
    /// Registers the shared legacy sync client (owner decisions O16 and O17) in an API that creates, updates or deletes dioceses, parishes or account logins (ParishAcutis, Diocese, Parish).
    /// </summary>
    public static class LegacyDioceseSyncExtension
    {
        /// <summary>
        /// Binds the LegacyDioceseApi section (BaseUrl, TokenMinutes, SyncTimeoutSeconds; SyncSigningKey (owner decision O18) from user-secrets or the environment only) and
        /// registers <see cref="ILegacyDioceseSyncClient"/> as a typed HTTP client.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the LegacyDioceseApi section.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddLegacyDioceseSyncSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<LegacyDioceseApiSetting>(configuration.GetSection(LegacyDioceseApiSetting.SectionName));
            services.AddHttpClient<ILegacyDioceseSyncClient, LegacyDioceseSyncClient>();

            return services;
        }
    }
}
