namespace CatholicConnect.Unified
{
    /// <summary>
    /// Decides where the API documentation pages (Swagger UI, the Swagger JSON, Scalar) are served (security review L4): only in Development and Staging, never in Pilot or Live.
    /// </summary>
    public static class SwaggerExposure
    {
        /// <summary>
        /// Whether the documentation pages are served in the given environment.
        /// </summary>
        /// <param name="environment">The hosting environment of the application.</param>
        /// <returns>True in Development and Staging, false elsewhere.</returns>
        public static bool IsEnabled(IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            return environment.IsDevelopment() || environment.IsStaging();
        }
    }
}
