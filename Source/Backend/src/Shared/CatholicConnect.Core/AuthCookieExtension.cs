namespace CatholicConnect.Core
{
    /// <summary>
    /// Opt-in reading of the Diocese portal's sign-in cookie (<see cref="AuthCookie"/>) by the JWT bearer handler. Only the hosts the Diocese app calls register it
    /// (Diocese, AI Assistant); a host that does not is unchanged. A request with an Authorization header is handled exactly as before.
    /// </summary>
    public static class AuthCookieExtension
    {
        /// <summary>
        /// Adds the cookie as a second place the bearer handler takes the token from; it is called after AddAuthenticationSetup.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddAuthCookieReading(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Events.OnMessageReceived += OnMessageReceivedAsync);
            return services;
        }

        /// <summary>
        /// Takes the token from the sign-in cookie when the request carries no Authorization header (and, on a request that changes data, the matching CSRF header).
        /// </summary>
        /// <param name="context">The message being authenticated.</param>
        /// <returns>A completed task.</returns>
        public static Task OnMessageReceivedAsync(MessageReceivedContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            context.Token ??= AuthCookie.ReadToken(context.Request);
            return Task.CompletedTask;
        }

        /// <summary>
        /// The SameSite mode of the sign-in cookie: Strict in every deployed environment (the app and the API are sites of one domain over https); None in
        /// Development, where the app runs over http and the gateway over https, which browsers treat as two sites.
        /// </summary>
        /// <param name="environment">The host environment.</param>
        /// <returns>The SameSite mode.</returns>
        public static SameSiteMode CookieSameSite(IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            return environment.IsDevelopment() ? SameSiteMode.None : SameSiteMode.Strict;
        }
    }
}
