namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for the report export policy of <see cref="PublicRateLimit"/> (PHASE.md D9-14, U9-07): the permits come from RateLimit:ReportExportPermitLimit with
    /// the default of 10, and the exports are counted per account (the UserId claim), so another account keeps its own window; the global limiter
    /// (JP9 review fix S4) lets at most four exports run at once on the instance, with no queue, and leaves every other endpoint unlimited.
    /// </summary>
    public class ReportExportRateLimitTests
    {
        /// <summary>Builds an HTTP context signed in as an account.</summary>
        /// <param name="accountId">The account id of the UserId claim.</param>
        /// <returns>The context.</returns>
        private static DefaultHttpContext Context(string accountId)
        {
            return new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SessionField.UserId, accountId)], "test")) };
        }

        [Fact]
        public void ReportExportPermitLimit_ReadsTheSettingOrTheDefault()
        {
            var set = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [PublicRateLimit.ReportExportSettingName] = "3" }).Build();

            Assert.Equal("RateLimit:ReportExportPermitLimit", PublicRateLimit.ReportExportSettingName);
            Assert.Equal(3, PublicRateLimit.PermitLimit(set, PublicRateLimit.ReportExportSettingName, PublicRateLimit.DefaultReportExportPermitLimit));
            Assert.Equal(10, PublicRateLimit.PermitLimit(new ConfigurationBuilder().Build(), PublicRateLimit.ReportExportSettingName, PublicRateLimit.DefaultReportExportPermitLimit));
        }

        [Fact]
        public async Task ExportWindow_RefusesTheEleventhExportOfOneAccountAndCountsEachAccountApart()
        {
            using var partitioned = PartitionedRateLimiter.Create<HttpContext, string>(context => PublicRateLimit.Window(PublicRateLimit.AccountKey(context), PublicRateLimit.DefaultReportExportPermitLimit));
            for (int i = 0; i < PublicRateLimit.DefaultReportExportPermitLimit; i++)
            {
                Assert.True((await partitioned.AcquireAsync(Context("42"))).IsAcquired);
            }

            Assert.False((await partitioned.AcquireAsync(Context("42"))).IsAcquired);
            Assert.True((await partitioned.AcquireAsync(Context("43"))).IsAcquired);
        }

        [Fact]
        public void AddPublicRateLimit_RegistersTheExportPolicy()
        {
            var services = new ServiceCollection();
            services.AddPublicRateLimit(new ConfigurationBuilder().Build());
            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;

            Assert.NotNull(options);
            Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
            Assert.NotNull(options.GlobalLimiter);
        }

        /// <summary>Builds an HTTP context routed to an endpoint that names a rate policy (or none).</summary>
        /// <param name="policy">The policy name of the endpoint's EnableRateLimiting, or null for an endpoint without one.</param>
        /// <returns>The context.</returns>
        private static DefaultHttpContext Routed(string? policy)
        {
            var context = new DefaultHttpContext();
            context.SetEndpoint(new Endpoint(null, policy is null ? EndpointMetadataCollection.Empty : new EndpointMetadataCollection(new EnableRateLimitingAttribute(policy)), "test"));
            return context;
        }

        [Fact]
        public async Task ExportConcurrency_FifthExportWhileFourRun_IsRefusedAndFreedPermitIsReused()
        {
            using var global = PartitionedRateLimiter.Create<HttpContext, string>(PublicRateLimit.ExportConcurrency);
            List<RateLimitLease> running = [];
            for (int i = 0; i < PublicRateLimit.ReportExportConcurrencyLimit; i++)
            {
                var lease = await global.AcquireAsync(Routed(PublicRateLimit.ReportExportPolicy));
                Assert.True(lease.IsAcquired);
                running.Add(lease);
            }

            Assert.Equal(4, PublicRateLimit.ReportExportConcurrencyLimit);
            Assert.False((await global.AcquireAsync(Routed(PublicRateLimit.ReportExportPolicy))).IsAcquired);
            running[0].Dispose();
            using var next = await global.AcquireAsync(Routed(PublicRateLimit.ReportExportPolicy));
            Assert.True(next.IsAcquired);
            foreach (var lease in running.Skip(1))
            {
                lease.Dispose();
            }
        }

        [Fact]
        public async Task ExportConcurrency_OtherEndpoints_AreNotLimited()
        {
            using var global = PartitionedRateLimiter.Create<HttpContext, string>(PublicRateLimit.ExportConcurrency);
            List<RateLimitLease> exports = [];
            for (int i = 0; i < PublicRateLimit.ReportExportConcurrencyLimit; i++)
            {
                exports.Add(await global.AcquireAsync(Routed(PublicRateLimit.ReportExportPolicy)));
            }

            for (int i = 0; i < 20; i++)
            {
                Assert.True((await global.AcquireAsync(Routed(PublicRateLimit.ReportPagePolicy))).IsAcquired);
                Assert.True((await global.AcquireAsync(Routed(null))).IsAcquired);
                Assert.True((await global.AcquireAsync(new DefaultHttpContext())).IsAcquired);
            }

            foreach (var lease in exports)
            {
                lease.Dispose();
            }
        }
    }
}
