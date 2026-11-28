namespace CatholicConnect.Parish.API.Security
{
    /// <summary>
    /// The rate limit of the anonymous endpoints of the Parish API (decision P37: the public registration has no sign-in and no captcha): a fixed window per
    /// client address. Behind the gateway the client address is the first X-Forwarded-For value the gateway sets; a direct call uses the remote address. A refused
    /// call answers 429 with the ResultArgs envelope and a catalog message.
    /// </summary>
    public static class PublicRateLimit
    {
        /// <summary>The name of the policy (EnableRateLimiting on the anonymous controllers).</summary>
        public const string PolicyName = "PublicRegistration";

        /// <summary>The calls one client address may make per window.</summary>
        public const int PermitLimit = 20;

        /// <summary>The name of the policy of the anonymous payment callback (EnableRateLimiting on StorePaymentCallbackController).</summary>
        public const string CallbackPolicyName = "StorePaymentCallback";

        /// <summary>The callbacks one client address may make per window: well above the retry rate of the payment provider (the signature is the control, the limit only stops a flood).</summary>
        public const int CallbackPermitLimit = 600;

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
        public static IServiceCollection AddPublicRateLimit(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    new ResultArgs { StatusCode = StatusCodes.Status429TooManyRequests, StatusMessage = ParishMessages.TooManyRequests }, token));
                options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = PermitLimit,
                    Window = TimeSpan.FromSeconds(WindowSeconds),
                    QueueLimit = 0
                }));
                options.AddPolicy(CallbackPolicyName, context => RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = CallbackPermitLimit,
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
