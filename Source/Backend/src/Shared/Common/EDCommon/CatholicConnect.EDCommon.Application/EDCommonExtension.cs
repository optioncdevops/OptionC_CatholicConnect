namespace CatholicConnect.EDCommon.Application
{
    /// <summary>
    /// Dependency injection registrations of the EDCommon library, the code shared by the Event and Donor services.
    /// The library is compiled into those hosts and registered like their own repositories and services; it has no controller and runs on no port of its own.
    /// </summary>
    public static class EDCommonExtension
    {
        /// <summary>
        /// Registers the repositories and services of the EDCommon library. The Event and Donor hosts call it from their own AddDIServicesSetup,
        /// after IDapperHandler is registered; add each new repository and service of the library under the matching comment group.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddEDCommonSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // Infrastructure

            // Application

            return services;
        }

        /// <summary>
        /// Registers the CFR sync shared by the Event and Donor hosts: the CfrSync settings (CfrSync:BaseUrl, ClientId, ClientSecret; the secret comes from user secrets or the
        /// environment, never from a committed file), the token cache, the HttpClient of the CFR.Sync calls, the client (a singleton, so the access token is shared), the repository
        /// and the two services. Call it from AddDIServicesSetup after IDapperHandler and UserContextData are registered.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">The host configuration that holds the CfrSync section.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddCfrSyncSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // Infrastructure
            services.AddScoped<ICfrSyncRepository, CfrSyncRepository>();
            services.AddScoped<ICfrLaunchRepository, CfrLaunchRepository>();

            // Application
            services.Configure<EDCfrSyncSetting>(configuration.GetSection(EDCfrSyncSetting.SectionName));
            services.Configure<CfrLaunchSetting>(configuration.GetSection(CfrLaunchSetting.SectionName));
            services.AddHttpBearerTokenCacheSetup();
            services.AddHttpClient(CfrSyncConstants.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(CfrSyncConstants.TimeoutSeconds));
            services.AddSingleton<ICfrSyncClient, CfrSyncClient>();
            services.AddSingleton<ICfrLaunchClient, CfrLaunchClient>();
            services.AddScoped<ICfrLaunchRouter, CfrLaunchRouter>();
            services.AddScoped<ICfrPushService, CfrPushService>();
            services.AddScoped<ICfrSyncService, CfrSyncService>();

            return services;
        }
    }
}
