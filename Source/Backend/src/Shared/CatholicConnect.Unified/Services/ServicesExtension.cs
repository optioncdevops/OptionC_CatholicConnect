namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Registers the shared file service in a service host.
    /// </summary>
    public static class ServicesExtension
    {
        /// <summary>
        /// Binds the ApplicationFilePath section and registers <see cref="IFileHandlerService"/>.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the ApplicationFilePath section.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddFileHandlerSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<ApplicationFilePathSetting>(configuration.GetSection(ApplicationFilePathSetting.SectionName));
            services.AddScoped<IFileHandlerService, FileHandlerService>();

            return services;
        }

        /// <summary>
        /// Registers Data Protection and <see cref="IFileLinkService"/> (signed, short-lived links to stored files), for a host that also maps FileLinkExtension.MapFileLinks.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddFileLinkSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddDataProtection();
            services.AddSingleton<IFileLinkService, FileLinkService>();

            return services;
        }

        /// <summary>
        /// Registers <see cref="IHttpBearerTokenCache"/> as a singleton (for services that sign in to remote HTTP APIs).
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddHttpBearerTokenCacheSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<IHttpBearerTokenCache, HttpBearerTokenCache>();

            return services;
        }
    }
}
