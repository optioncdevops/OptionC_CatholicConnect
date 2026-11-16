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

            // Application
            services.AddScoped<IReligiousPersonService, ReligiousPersonService>();
            services.AddValidatorsFromAssembly(typeof(DPCommonExtension).Assembly);

            return services;
        }
    }
}
