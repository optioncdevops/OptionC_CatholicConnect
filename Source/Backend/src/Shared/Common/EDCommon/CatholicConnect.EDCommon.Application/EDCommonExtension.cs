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
    }
}
