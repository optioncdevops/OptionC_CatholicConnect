namespace CatholicConnect.AIAssistant.API.Security
{
    /// <summary>
    /// The per-user rate limit of the portal chat (security review: one user could fire many provider calls at once and spend the organization's tokens). Two policies, both partitioned by the user of the
    /// verified token (UserContextData.UserId, never a value from the request; a call with no user is counted under its client address): <see cref="SendPolicyName"/> on SendAIChatMessage (messages in
    /// flight and messages per minute, <see cref="AIChatSendLimiter"/>) and <see cref="StartPolicyName"/> on StartAIChatConversation (conversations per minute). The numbers are the settings
    /// MaxConcurrentSendsPerUser, SendsPerMinutePerUser and ConversationStartsPerMinutePerUser of the AIChat section. A refused call answers 429 with the ResultArgs envelope and a catalog message in
    /// English or Spanish by the Accept-Language header (the user's account language is not read: the limit runs before any database call).
    /// </summary>
    public static class AIChatRateLimit
    {
        /// <summary>The name of the policy of SendAIChatMessage.</summary>
        public const string SendPolicyName = "AIChatSend";

        /// <summary>The name of the policy of StartAIChatConversation.</summary>
        public const string StartPolicyName = "AIChatStart";

        /// <summary>The length of the window in seconds.</summary>
        public const int WindowSeconds = 60;

        /// <summary>The prefix of the partition of a signed-in user.</summary>
        public const string UserPartitionPrefix = "user:";

        /// <summary>The prefix of the partition of a call with no user.</summary>
        public const string ClientPartitionPrefix = "client:";

        /// <summary>The partition of a call whose address is unknown.</summary>
        public const string UnknownClient = "unknown";

        /// <summary>
        /// Registers the two policies and the 429 answer.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddAIChatRateLimit(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    new ResultArgs { StatusCode = StatusCodes.Status429TooManyRequests, StatusMessage = AIChatTexts.Get(AIChatText.TooManyRequests, AIChatTexts.ResolveRequestLanguage(context.HttpContext.Request.Headers.AcceptLanguage.ToString())) }, token));
            });
            services.AddOptions<RateLimiterOptions>().Configure<IOptions<AIChatSetting>>((options, chat) =>
            {
                var setting = chat.Value;
                options.AddPolicy(SendPolicyName, context => RateLimitPartition.Get(PartitionKey(context), _ => new AIChatSendLimiter(setting.MaxConcurrentSendsPerUser, setting.SendsPerMinutePerUser)));
                options.AddPolicy(StartPolicyName, context => RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = setting.ConversationStartsPerMinutePerUser,
                    Window = TimeSpan.FromSeconds(WindowSeconds),
                    QueueLimit = 0
                }));
            });
            return services;
        }

        /// <summary>
        /// The partition a call is counted under: the user of the verified token, else the client address.
        /// </summary>
        /// <param name="context">The HTTP context of the call.</param>
        /// <returns>The partition key.</returns>
        public static string PartitionKey(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            int userId = UserContextData.FromClaims(context.User).UserId;
            return userId > 0 ? UserPartitionPrefix + userId.ToString(CultureInfo.InvariantCulture) : ClientPartitionPrefix + (context.Connection.RemoteIpAddress?.ToString() ?? UnknownClient);
        }
    }
}
