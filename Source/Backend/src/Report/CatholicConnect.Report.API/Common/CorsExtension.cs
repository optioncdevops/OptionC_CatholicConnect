namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Registers the shared CORS policy used by the gateway and every API host.
    /// </summary>
    public static class CorsExtension
    {
        /// <summary>
        /// Registers the "AllowSpecificOrigins" policy. The optional Cors:AllowOrigin setting is a comma-separated list of origins. When it lists origins only those are
        /// allowed (with credentials); when it is "*" any origin is allowed, without credentials (the APIs use bearer tokens, not cookies). When it is absent any origin
        /// is allowed only in Development; in every other environment no cross-origin call is allowed until the origins are configured (security review L4).
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the Cors section.</param>
        /// <param name="environment">The hosting environment, which decides what an absent origin list means.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddCorsSetup(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(environment);

            string[] origins = (configuration[$"{Constant.ConfigSection.Cors}:AllowOrigin"] ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            services.AddCors(options => options.AddPolicy(Constant.CorsPolicy.AllowSpecificOrigins, policy =>
            {
                if (origins.Contains("*") || (origins.Length == 0 && environment.IsDevelopment()))
                {
                    policy.AllowAnyOrigin();
                }
                else if (origins.Length > 0)
                {
                    policy.WithOrigins(origins).AllowCredentials();
                }

                policy.AllowAnyMethod().AllowAnyHeader();
            }));

            return services;
        }
    }
}
