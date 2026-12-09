namespace CatholicConnect.JobPortal.API.Security
{
    /// <summary>
    /// The rate limit of the anonymous sign-in of the Job Portal API (JP0 security review): a fixed window per client address on AuthenticateLaunch, because every
    /// call makes an outbound CFR call with the Job Portal client credentials. Behind the gateway the client address is the first X-Forwarded-For value the gateway
    /// sets; a direct call uses the remote address. A refused call answers 429 with the ResultArgs envelope and a catalog message. The permits per window are the
    /// setting RateLimit:CredentialPermitLimit (the same pattern as the Donor API). Phase JP7 (PHASE.md D7-9) adds TalentPolicy: a fixed window per signed-in
    /// account (the UserId claim of the validated token) on SearchTalent, GetTalentProfile, GetInviteJobs and InviteToApply, with the permits of the setting
    /// RateLimit:TalentPermitLimit; it is per API instance, the first fence of the scraping guard (the exact cap is counted in the database). Phase JP9 (PHASE.md
    /// D9-14) adds ReportExportPolicy: the same window per account on the three report exports, with the permits of the setting RateLimit:ReportExportPermitLimit.
    /// The JP9 review adds ReportPagePolicy (S3): the same window per account on the three report pages, with the permits of the setting
    /// RateLimit:ReportPagePermitLimit; and the export concurrency limit (S4): a global limiter that lets at most ReportExportConcurrencyLimit exports run at once
    /// on one API instance (no queue), every other endpoint unlimited. Both export limits are per instance: with N instances the totals are N times larger, an
    /// accepted limit (PHASE.md section 7). Every refusal answers 429 through OnRejected with JobPortalMessages.TooManyRequests.
    /// </summary>
    public static class PublicRateLimit
    {
        /// <summary>The policy of the sign-in endpoint (EnableRateLimiting).</summary>
        public const string CredentialsPolicy = "JobPortalCredentials";

        /// <summary>The policy of the Talent Search actions (EnableRateLimiting, phase JP7).</summary>
        public const string TalentPolicy = "JobPortalTalent";

        /// <summary>The policy of the report exports (EnableRateLimiting, phase JP9).</summary>
        public const string ReportExportPolicy = "JobPortalReportExport";

        /// <summary>The policy of the report pages (EnableRateLimiting, JP9 review fix S3).</summary>
        public const string ReportPagePolicy = "JobPortalReportPage";

        /// <summary>The report page calls one account may make per window when the setting is absent (the TalentPolicy default).</summary>
        public const int DefaultReportPagePermitLimit = 60;

        /// <summary>The setting that holds the report page permit limit.</summary>
        public const string ReportPageSettingName = "RateLimit:ReportPagePermitLimit";

        /// <summary>The report exports that may run at once on one API instance (JP9 review fix S4); one more answers 429 at once (no queue).</summary>
        public const int ReportExportConcurrencyLimit = 4;

        /// <summary>The partition of the export concurrency limiter: one for every export of the instance.</summary>
        public const string ReportExportConcurrencyKey = "report-export";

        /// <summary>The report exports one account may make per window when the setting is absent.</summary>
        public const int DefaultReportExportPermitLimit = 10;

        /// <summary>The setting that holds the report export permit limit.</summary>
        public const string ReportExportSettingName = "RateLimit:ReportExportPermitLimit";

        /// <summary>The Talent Search calls one account may make per window when the setting is absent.</summary>
        public const int DefaultTalentPermitLimit = 60;

        /// <summary>The setting that holds the Talent Search permit limit.</summary>
        public const string TalentSettingName = "RateLimit:TalentPermitLimit";

        /// <summary>The partition of a Talent Search call without an account claim (the PosterAccess filter refuses such a call anyway).</summary>
        public const string UnknownAccount = "no-account";

        /// <summary>The sign-in calls one client address may make per window when the setting is absent.</summary>
        public const int DefaultCredentialPermitLimit = 20;

        /// <summary>The length of the window in seconds.</summary>
        public const int WindowSeconds = 60;

        /// <summary>The setting that holds the credential permit limit.</summary>
        public const string CredentialSettingName = "RateLimit:CredentialPermitLimit";

        /// <summary>The header the gateway sets with the client address.</summary>
        public const string ForwardedForHeader = "X-Forwarded-For";

        /// <summary>The partition of a call whose address is unknown.</summary>
        public const string UnknownClient = "unknown";

        /// <summary>
        /// Registers the credentials policy, the Talent Search policy, the report page and export policies, the export concurrency limiter (the global limiter)
        /// and the 429 answer.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">The configuration that holds the permit limit.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddPublicRateLimit(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            int credentialLimit = PermitLimit(configuration, CredentialSettingName, DefaultCredentialPermitLimit);
            int talentLimit = PermitLimit(configuration, TalentSettingName, DefaultTalentPermitLimit);
            int exportLimit = PermitLimit(configuration, ReportExportSettingName, DefaultReportExportPermitLimit);
            int pageLimit = PermitLimit(configuration, ReportPageSettingName, DefaultReportPagePermitLimit);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    new ResultArgs { StatusCode = StatusCodes.Status429TooManyRequests, StatusMessage = JobPortalMessages.TooManyRequests }, token));
                options.AddPolicy(CredentialsPolicy, context => Window(ClientKey(context), credentialLimit));
                options.AddPolicy(TalentPolicy, context => Window(AccountKey(context), talentLimit));
                options.AddPolicy(ReportExportPolicy, context => Window(AccountKey(context), exportLimit));
                options.AddPolicy(ReportPagePolicy, context => Window(AccountKey(context), pageLimit));
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ExportConcurrency);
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
        /// The account a Talent Search call, a report page or a report export is counted under: the UserId claim of the validated token, else one shared partition.
        /// </summary>
        /// <param name="context">The HTTP context of the call.</param>
        /// <returns>The partition key.</returns>
        public static string AccountKey(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            string? accountId = context.User.FindFirst(SessionField.UserId)?.Value;
            return string.IsNullOrEmpty(accountId) ? UnknownAccount : accountId;
        }

        /// <summary>
        /// The global partition of a call (JP9 review fix S4): a report export (an endpoint whose EnableRateLimiting names ReportExportPolicy) shares one
        /// concurrency limiter of ReportExportConcurrencyLimit permits with no queue, so the instance never builds more workbooks at once; any other call is not
        /// limited here. The global limiter runs before the endpoint policy and holds its permit until the answer is written.
        /// </summary>
        /// <param name="context">The HTTP context of the call (routed, so its endpoint is known).</param>
        /// <returns>The concurrency partition of the exports, or no limiter.</returns>
        public static RateLimitPartition<string> ExportConcurrency(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == ReportExportPolicy
                ? RateLimitPartition.GetConcurrencyLimiter(ReportExportConcurrencyKey, _ => new ConcurrencyLimiterOptions { PermitLimit = ReportExportConcurrencyLimit, QueueLimit = 0 })
                : RateLimitPartition.GetNoLimiter(string.Empty);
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
