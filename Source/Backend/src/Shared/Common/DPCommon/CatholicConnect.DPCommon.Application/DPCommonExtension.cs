namespace CatholicConnect.DPCommon.Application
{
    /// <summary>
    /// Dependency injection registrations of the DPCommon library, the code shared by the Diocese and Parish services.
    /// The library is compiled into those hosts and registered like their own repositories and services; it has no controller and runs on no port of its own.
    /// </summary>
    public static class DPCommonExtension
    {
        /// <summary>
        /// Registers the repositories and services of the DPCommon library. The Diocese and Parish hosts call it from their own AddDIServicesSetup,
        /// after IDapperHandler is registered; add each new repository and service of the library under the matching comment group.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDPCommonSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // Infrastructure
            services.AddScoped<IReligiousPersonRepository, ReligiousPersonRepository>();
            services.AddScoped<ILegacySyncRepository, LegacySyncRepository>();
            services.AddScoped<INewsRepository, NewsRepository>();
            services.AddScoped<IChurchEventRepository, ChurchEventRepository>();
            services.AddScoped<INewsletterRepository, NewsletterRepository>();
            services.AddScoped<ICircularRepository, CircularRepository>();

            // Application
            services.AddScoped<IReligiousPersonService, ReligiousPersonService>();
            services.AddScoped<INewsService, NewsService>();
            services.AddScoped<IChurchEventService, ChurchEventService>();
            services.AddScoped<INewsletterService, NewsletterService>();
            services.AddScoped<ICircularService, CircularService>();
            services.AddScoped<ILegacySyncQueueService, LegacySyncQueueService>();
            services.AddValidatorsFromAssembly(typeof(DPCommonExtension).Assembly);

            return services;
        }

        /// <summary>
        /// Registers the legacy sync operations and the background queue processor (owner decision O18) in the one host that runs the worker and calls the
        /// legacy API (the Diocese API). That host also registers the shared sync client (AddLegacyDioceseSyncSetup) and the LegacyDioceseApi settings; the
        /// Parish API only queues (AddDPCommonSetup) and holds no legacy key.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDPCommonLegacySyncSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddScoped<ILegacySyncService, LegacySyncService>();
            services.AddScoped<ILegacySyncProcessor, LegacySyncProcessor>();
            return services;
        }
    }
}
