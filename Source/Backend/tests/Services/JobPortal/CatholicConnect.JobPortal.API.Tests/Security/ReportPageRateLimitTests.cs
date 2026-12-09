namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for the report page policy of <see cref="PublicRateLimit"/> (JP9 review fix S3): the permits come from RateLimit:ReportPagePermitLimit with the
    /// default of 60 (the TalentPolicy value), and the pages are counted per account (the UserId claim), so another account keeps its own window.
    /// </summary>
    public class ReportPageRateLimitTests
    {
        private static readonly JsonSerializerOptions _webJson = new(JsonSerializerDefaults.Web);

        /// <summary>Builds an HTTP context signed in as an account.</summary>
        /// <param name="accountId">The account id of the UserId claim.</param>
        /// <returns>The context.</returns>
        private static DefaultHttpContext Context(string accountId)
        {
            return new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SessionField.UserId, accountId)], "test")) };
        }

        [Fact]
        public void ReportPagePermitLimit_SettingOrDefault_ReturnsTheLimit()
        {
            var set = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [PublicRateLimit.ReportPageSettingName] = "5" }).Build();
            var invalid = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [PublicRateLimit.ReportPageSettingName] = "0" }).Build();

            Assert.Equal("RateLimit:ReportPagePermitLimit", PublicRateLimit.ReportPageSettingName);
            Assert.Equal("JobPortalReportPage", PublicRateLimit.ReportPagePolicy);
            Assert.Equal(5, PublicRateLimit.PermitLimit(set, PublicRateLimit.ReportPageSettingName, PublicRateLimit.DefaultReportPagePermitLimit));
            Assert.Equal(60, PublicRateLimit.PermitLimit(new ConfigurationBuilder().Build(), PublicRateLimit.ReportPageSettingName, PublicRateLimit.DefaultReportPagePermitLimit));
            Assert.Equal(60, PublicRateLimit.PermitLimit(invalid, PublicRateLimit.ReportPageSettingName, PublicRateLimit.DefaultReportPagePermitLimit));
        }

        [Fact]
        public async Task PageWindow_SixtyFirstPageOfOneAccount_IsRefusedAndAnotherAccountIsNot()
        {
            using var partitioned = PartitionedRateLimiter.Create<HttpContext, string>(context => PublicRateLimit.Window(PublicRateLimit.AccountKey(context), PublicRateLimit.DefaultReportPagePermitLimit));
            for (int i = 0; i < PublicRateLimit.DefaultReportPagePermitLimit; i++)
            {
                Assert.True((await partitioned.AcquireAsync(Context("42"))).IsAcquired);
            }

            Assert.False((await partitioned.AcquireAsync(Context("42"))).IsAcquired);
            Assert.True((await partitioned.AcquireAsync(Context("43"))).IsAcquired);
        }

        [Fact]
        public async Task AddPublicRateLimit_PagePolicy_IsRegisteredAndRejectsWith429AndTheCatalogText()
        {
            var services = new ServiceCollection();
            services.AddPublicRateLimit(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [PublicRateLimit.ReportPageSettingName] = "1" }).Build());
            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();

            await options.OnRejected!(new OnRejectedContext { HttpContext = context, Lease = new TestLease() }, CancellationToken.None);
            context.Response.Body.Position = 0;
            var body = await JsonSerializer.DeserializeAsync<ResultArgs>(context.Response.Body, _webJson);

            Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
            Assert.Equal(JobPortalMessages.TooManyRequests, body!.StatusMessage);
            Assert.Equal(StatusCodes.Status429TooManyRequests, body.StatusCode);
        }
    }

    /// <summary>
    /// A refused lease for the OnRejected test: not acquired, no metadata.
    /// </summary>
    public sealed class TestLease: RateLimitLease
    {
        /// <summary>Gets a value indicating whether the lease was acquired: never.</summary>
        public override bool IsAcquired => false;

        /// <summary>Gets the metadata names: none.</summary>
        public override IEnumerable<string> MetadataNames => [];

        /// <summary>Reads a metadata value: none is held.</summary>
        /// <param name="metadataName">The metadata name.</param>
        /// <param name="metadata">Always null.</param>
        /// <returns>Always false.</returns>
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }
}
