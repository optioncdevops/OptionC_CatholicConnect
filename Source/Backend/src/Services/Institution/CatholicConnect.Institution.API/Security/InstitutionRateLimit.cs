namespace CatholicConnect.Institution.API.Security
{
    /// <summary>
    /// The rate limit of the anonymous credential endpoints of the Institution API (SignIn, AuthenticateLaunch, ForgotPassword, SetPassword: guessing, enumeration and
    /// mail-bombing; the Parish and Donor pattern): a fixed window per client address. Behind the gateway the client address is the first X-Forwarded-For value the gateway sets; a
    /// direct call uses the remote address. A refused call answers 429 with the ResultArgs envelope and a catalog message.
    /// </summary>
    public static class InstitutionRateLimit
    {
        /// <summary>The policy of the credential endpoints (EnableRateLimiting).</summary>
        public const string CredentialsPolicy = "InstitutionCredentials";

        /// <summary>The credential calls one client address may make per window.</summary>
        public const int PermitLimit = 20;

        /// <summary>The length of the window in seconds.</summary>
        public const int WindowSeconds = 60;

        /// <summary>The header the gateway sets with the client address.</summary>
        public const string ForwardedForHeader = "X-Forwarded-For";

        /// <summary>The partition of a call whose address is unknown.</summary>
        public const string UnknownClient = "unknown";

        /// <summary>
        /// Registers the policy and the 429 answer.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddInstitutionRateLimit(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(new ResultArgs { StatusCode = StatusCodes.Status429TooManyRequests, StatusMessage = InstitutionMessages.TooManyRequests }, token));
                options.AddPolicy(CredentialsPolicy, context => RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = PermitLimit,
                    Window = TimeSpan.FromSeconds(WindowSeconds),
                    QueueLimit = 0
                }));
            });
            return services;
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
    }
}
