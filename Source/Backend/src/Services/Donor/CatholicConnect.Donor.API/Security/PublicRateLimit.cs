namespace CatholicConnect.Donor.API.Security
{
    /// <summary>
    /// The rate limits of the anonymous and credential endpoints of the Donor API (phase 8 security review): a fixed window per client address. Two policies:
    /// Credentials (sign-in, forgot and reset password, the sign-up organisations, the e-mail check and sign-up: guessing, enumeration and mail-bombing) and Public
    /// (the anonymous Resolve of an event or survey share link: token guessing). Behind the gateway the client address is the first X-Forwarded-For value the
    /// gateway sets; a direct call uses the remote address. A refused call answers 429 with the ResultArgs envelope and a catalog message. The permits per window
    /// are the settings RateLimit:CredentialPermitLimit and RateLimit:PublicPermitLimit. A third policy, Payment, counts per signed-in user (else per address) the calls
    /// that send a card or bank account to MattMoney (PaymentMethod/Add, Make Donation): card testing, and MattMoney's own rate limit is shared by every
    /// organisation (RateLimit:PaymentPermitLimit). MattMoney's webhook is not limited (MattMoney sends an update again on a 429).
    /// </summary>
    public static class PublicRateLimit
    {
        /// <summary>The policy of the credential endpoints (EnableRateLimiting).</summary>
        public const string CredentialsPolicy = "DonorCredentials";

        /// <summary>The policy of the anonymous public reads (EnableRateLimiting).</summary>
        public const string PublicPolicy = "DonorPublic";

        /// <summary>The policy of the calls that send a card or bank account to MattMoney (EnableRateLimiting), counted per signed-in user.</summary>
        public const string PaymentPolicy = "DonorPayment";

        /// <summary>The payment calls one user may make per window when the setting is absent.</summary>
        public const int DefaultPaymentPermitLimit = 10;

        /// <summary>The setting that holds the payment permit limit.</summary>
        public const string PaymentSettingName = "RateLimit:PaymentPermitLimit";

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
        /// Registers the three policies and the 429 answer.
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
            int paymentLimit = PermitLimit(configuration, PaymentSettingName, DefaultPaymentPermitLimit);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    new ResultArgs { StatusCode = StatusCodes.Status429TooManyRequests, StatusMessage = DonorMessages.TooManyRequests }, token));
                options.AddPolicy(CredentialsPolicy, context => Window(ClientKey(context), credentialLimit));
                options.AddPolicy(PublicPolicy, context => Window(ClientKey(context), publicLimit));
                options.AddPolicy(PaymentPolicy, context => Window(context.User.FindFirst(SessionField.UserId)?.Value is { Length: > 0 } user ? "user:" + user : ClientKey(context), paymentLimit));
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
