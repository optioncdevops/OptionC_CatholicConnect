namespace CatholicConnect.Unified
{
    /// <summary>
    /// Registers the shared CORS policy used by the gateway and every API host.
    /// </summary>
    public static class CorsExtension
    {
        /// <summary>
        /// Registers the "AllowSpecificOrigins" policy. The optional Cors:AllowOrigin setting is a comma-separated list of origins;
        /// when it is absent (or "*") any origin is allowed, without credentials (the APIs use bearer tokens, not cookies).
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the Cors section.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddCorsSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            string[] origins = (configuration[$"{Constant.ConfigSection.Cors}:AllowOrigin"] ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            services.AddCors(options => options.AddPolicy(Constant.CorsPolicy.AllowSpecificOrigins, policy =>
            {
                if (origins.Length == 0 || origins.Contains("*"))
                {
                    policy.AllowAnyOrigin();
                }
                else
                {
                    policy.WithOrigins(origins).AllowCredentials();
                }

                policy.AllowAnyMethod().AllowAnyHeader();
            }));

            return services;
        }
    }
}
