namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Registers the shared file service in a service host.
    /// </summary>
    public static class ServicesExtension
    {
        /// <summary>
        /// Binds the ApplicationFilePath section (the common document folder, Doc_BasePath, the same in every app) and registers <see cref="IFileHandlerService"/>
        /// rooted at the host's own portal folder under it ({Doc_BasePath}\{portalFolder}).
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the ApplicationFilePath section.</param>
        /// <param name="portalFolder">The host's portal folder, a <see cref="FilePortalFolder"/> name (set in code, never in configuration).</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddFileHandlerSetup(this IServiceCollection services, IConfiguration configuration, string portalFolder)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(portalFolder);

            services.Configure<ApplicationFilePathSetting>(configuration.GetSection(ApplicationFilePathSetting.SectionName));
            services.PostConfigure<ApplicationFilePathSetting>(setting => setting.PortalFolder = portalFolder);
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
        /// Registers a second <see cref="IFileHandlerService"/>, rooted at the Diocese/Parish portal folder under the same common document folder
        /// ({Doc_BasePath}\<see cref="FilePortalFolder.DPCommon"/>), under the key <see cref="FilePortalFolder.DPCommonFileHandlerKey"/>, for a host that is not
        /// Diocese or Parish but keeps files the Diocese and Parish portals show (owner decision 2026-12-02: one logo per diocese and parish). No setting of its
        /// own: call it after AddFileHandlerSetup, which binds Doc_BasePath. The host's own file handler is not changed.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddDPCommonFileHandlerSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddKeyedScoped<IFileHandlerService>(FilePortalFolder.DPCommonFileHandlerKey, (provider, _) => new FileHandlerService(Options.Create(new ApplicationFilePathSetting { DocBasePath = provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value.DocBasePath, PortalFolder = FilePortalFolder.DPCommon })));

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
