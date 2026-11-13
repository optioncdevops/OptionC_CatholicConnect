namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="PublicRateLimit"/>: the client address a call is counted under (the first X-Forwarded-For value the gateway sets, else the remote
    /// address, else "unknown"), the window values, and the registration of the policy.
    /// </summary>
    public class PublicRateLimitTests
    {
        [Fact]
        public void ClientKey_ForwardedHeader_TakesItsFirstAddress()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers[PublicRateLimit.ForwardedForHeader] = "203.0.113.7, 10.0.0.2";
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;

            Assert.Equal("203.0.113.7", PublicRateLimit.ClientKey(context));
        }

        [Fact]
        public void ClientKey_NoHeader_TakesTheRemoteAddress()
        {
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.4");

            Assert.Equal("198.51.100.4", PublicRateLimit.ClientKey(context));
        }

        [Fact]
        public void ClientKey_NoAddressAtAll_IsUnknown()
        {
            Assert.Equal(PublicRateLimit.UnknownClient, PublicRateLimit.ClientKey(new DefaultHttpContext()));
        }

        [Fact]
        public void ClientKey_NullContext_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PublicRateLimit.ClientKey(null!));
        }

        [Fact]
        public void Window_IsTwentyCallsAMinute()
        {
            Assert.Equal(20, PublicRateLimit.PermitLimit);
            Assert.Equal(60, PublicRateLimit.WindowSeconds);
        }

        [Fact]
        public void AddPublicRateLimit_RegistersTheLimiterOptions()
        {
            var services = new ServiceCollection();

            services.AddPublicRateLimit();

            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;
            Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
            Assert.NotNull(options.OnRejected);
        }
    }
}
