namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// The rate limits of the anonymous and credential endpoints of the Event API (security review 2026-11-17, finding M2): a fixed window per client address. Two
    /// policies: Credentials (sign-in, sign-up, sending a verification code: guessing and mail-bombing) and Public (the anonymous PublicEvent reads: scraping). Behind the
    /// gateway the client address is the first X-Forwarded-For value the gateway sets; a direct call uses the remote address. A refused call answers 429 with the
    /// ResultArgs envelope and a catalog message. The permits per window are the settings RateLimit:CredentialPermitLimit and RateLimit:PublicPermitLimit.
    /// </summary>
    public static class PublicRateLimit
    {
        /// <summary>The policy of the credential endpoints (EnableRateLimiting).</summary>
        public const string CredentialsPolicy = "EventCredentials";

        /// <summary>The policy of the participant sign-up (EnableRateLimiting; QA D73): stricter than the credential policy, because every call can create an account and send mail.</summary>
        public const string SignUpPolicy = "EventSignUp";

        /// <summary>The sign-ups one client address may make per window when the setting is absent.</summary>
        public const int DefaultSignUpPermitLimit = 5;

        /// <summary>The setting that holds the sign-up permit limit.</summary>
        public const string SignUpSettingName = "RateLimit:SignUpPermitLimit";

        /// <summary>The policy of the anonymous public reads (EnableRateLimiting).</summary>
        public const string PublicPolicy = "EventPublic";

        /// <summary>The credential calls one client address may make per window when the setting is absent.</summary>
        public const int DefaultCredentialPermitLimit = 20;

        /// <summary>The public reads one client address may make per window when the setting is absent.</summary>
        public const int DefaultPublicPermitLimit = 300;

        /// <summary>The length of the window in seconds.</summary>
        public const int WindowSeconds = 60;

        /// <summary>The setting that holds the credential permit limit.</summary>
        public const string CredentialSettingName = "RateLimit:CredentialPermitLimit";

        /// <summary>The setting that holds the public permit limit.</summary>
        public const string PublicSettingName = "RateLimit:PublicPermitLimit";

        /// <summary>The header the gateway sets with the client address.</summary>
        public const string ForwardedForHeader = "X-Forwarded-For";

        /// <summary>The partition of a call whose address is unknown.</summary>
        public const string UnknownClient = "unknown";

        /// <summary>
        /// Registers the two policies and the 429 answer.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">The configuration that holds the permit limits.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddPublicRateLimit(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            int credentialLimit = PermitLimit(configuration, CredentialSettingName, DefaultCredentialPermitLimit);
            int publicLimit = PermitLimit(configuration, PublicSettingName, DefaultPublicPermitLimit);
            int signUpLimit = PermitLimit(configuration, SignUpSettingName, DefaultSignUpPermitLimit);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    new ResultArgs { StatusCode = StatusCodes.Status429TooManyRequests, StatusMessage = EventMessages.TooManyRequests }, token));
                options.AddPolicy(CredentialsPolicy, context => Window(ClientKey(context), credentialLimit));
                options.AddPolicy(SignUpPolicy, context => Window(ClientKey(context), signUpLimit));
                options.AddPolicy(PublicPolicy, context => Window(ClientKey(context), publicLimit));
            });
            return services;
        }

        /// <summary>
        /// The permit limit of a setting: its value when it is a positive whole number, else the default.
        /// </summary>
        /// <param name="configuration">The configuration to read.</param>
        /// <param name="name">The setting name.</param>
        /// <param name="defaultLimit">The value used when the setting is absent or invalid.</param>
        /// <returns>The permit limit.</returns>
        public static int PermitLimit(IConfiguration configuration, string name, int defaultLimit)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            return int.TryParse(configuration[name], out int value) && value > 0 ? value : defaultLimit;
        }

        /// <summary>
        /// The client address a call is counted under: the first X-Forwarded-For value, else the remote address.
        /// </summary>
        /// <param name="context">The HTTP context of the call.</param>
        /// <returns>The partition key.</returns>
        public static string ClientKey(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            string forwarded = context.Request.Headers[ForwardedForHeader].ToString();
            string first = forwarded.Split(',')[0].Trim();
            return first.Length > 0 ? first : context.Connection.RemoteIpAddress?.ToString() ?? UnknownClient;
        }

        /// <summary>
        /// A fixed window of the given size for one client.
        /// </summary>
        /// <param name="key">The client key.</param>
        /// <param name="permitLimit">The calls allowed per window.</param>
        /// <returns>The partition of the client.</returns>
        public static RateLimitPartition<string> Window(string key, int permitLimit)
        {
            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(WindowSeconds),
                QueueLimit = 0
            });
        }
    }
}
