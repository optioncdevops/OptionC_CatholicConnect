namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for the Talent Search policy of <see cref="PublicRateLimit"/> (PHASE.md D7-9): the calls are counted per account (the UserId claim of the token,
    /// never the client address, so changing the address does not reset the count), and the permits come from RateLimit:TalentPermitLimit with the default of 60.
    /// </summary>
    public class TalentRateLimitTests
    {
        /// <summary>Builds an HTTP context signed in as an account, from a given address.</summary>
        /// <param name="accountId">The account id of the UserId claim, or null for no claim.</param>
        /// <param name="address">The X-Forwarded-For value.</param>
        /// <returns>The context.</returns>
        private static DefaultHttpContext Context(string? accountId, string address)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers[PublicRateLimit.ForwardedForHeader] = address;
            if (accountId is not null)
            {
                context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SessionField.UserId, accountId)], "test"));
            }

            return context;
        }

        [Fact]
        public void AccountKey_IsTheAccountOfTheToken_NotTheAddress()
        {
            Assert.Equal("42", PublicRateLimit.AccountKey(Context("42", "10.0.0.1")));
            Assert.Equal("42", PublicRateLimit.AccountKey(Context("42", "10.0.0.2")));
            Assert.Equal("43", PublicRateLimit.AccountKey(Context("43", "10.0.0.1")));
            Assert.Equal(PublicRateLimit.UnknownAccount, PublicRateLimit.AccountKey(Context(null, "10.0.0.1")));
        }

        [Fact]
        public void TalentPermitLimit_ReadsTheSettingOrTheDefault()
        {
            var set = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [PublicRateLimit.TalentSettingName] = "5" }).Build();
            var invalid = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [PublicRateLimit.TalentSettingName] = "-1" }).Build();

            Assert.Equal(5, PublicRateLimit.PermitLimit(set, PublicRateLimit.TalentSettingName, PublicRateLimit.DefaultTalentPermitLimit));
            Assert.Equal(60, PublicRateLimit.PermitLimit(invalid, PublicRateLimit.TalentSettingName, PublicRateLimit.DefaultTalentPermitLimit));
            Assert.Equal(60, PublicRateLimit.PermitLimit(new ConfigurationBuilder().Build(), PublicRateLimit.TalentSettingName, PublicRateLimit.DefaultTalentPermitLimit));
        }

        [Fact]
        public async Task TalentWindow_RefusesTheCallOverTheLimitOfOneAccountAndCountsEachAccountApart()
        {
            using var partitioned = PartitionedRateLimiter.Create<HttpContext, string>(context => PublicRateLimit.Window(PublicRateLimit.AccountKey(context), 2));
            Assert.True((await partitioned.AcquireAsync(Context("42", "10.0.0.1"))).IsAcquired);
            Assert.True((await partitioned.AcquireAsync(Context("42", "10.0.0.9"))).IsAcquired);
            Assert.False((await partitioned.AcquireAsync(Context("42", "10.0.0.7"))).IsAcquired);
            Assert.True((await partitioned.AcquireAsync(Context("43", "10.0.0.1"))).IsAcquired);
        }
    }
}
