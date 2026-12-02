namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="ClientRequestInfo"/>: the client address and browser written to the login history come only from the connection and the headers,
    /// are cleaned and capped, and a spoofed X-Forwarded-For prefix is ignored.
    /// </summary>
    public class ClientRequestInfoTests
    {
        private static DefaultHttpContext Context(string? forwardedFor = null, string? userAgent = null, string? remote = "198.51.100.7")
        {
            var context = new DefaultHttpContext();
            if (remote is not null)
            {
                context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(remote);
            }

            if (forwardedFor is not null)
            {
                context.Request.Headers[ClientRequestInfo.ForwardedForHeader] = forwardedFor;
            }

            if (userAgent is not null)
            {
                context.Request.Headers.UserAgent = userAgent;
            }

            return context;
        }

        [Fact]
        public void From_NullContext_ReturnsEmptyInformation()
        {
            var info = ClientRequestInfo.From(null);

            Assert.Null(info.IpAddress);
            Assert.Null(info.Browser);
        }

        [Fact]
        public void From_DirectCall_UsesTheRemoteAddressAndTheUserAgent()
        {
            var info = ClientRequestInfo.From(Context(userAgent: "Mozilla/5.0 Test"));

            Assert.Equal("198.51.100.7", info.IpAddress);
            Assert.Equal("Mozilla/5.0 Test", info.Browser);
        }

        [Fact]
        public void From_BehindTheGateway_UsesTheLastForwardedAddress()
        {
            var info = ClientRequestInfo.From(Context(forwardedFor: "203.0.113.9"));

            Assert.Equal("203.0.113.9", info.IpAddress);
        }

        [Fact]
        public void From_SpoofedForwardedPrefix_IgnoresTheValuesTheCallerWrote()
        {
            var info = ClientRequestInfo.From(Context(forwardedFor: "10.0.0.1, 203.0.113.9"));

            Assert.Equal("203.0.113.9", info.IpAddress);
        }

        [Theory]
        [InlineData("not-an-address")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("")]
        public void From_ForwardedValueIsNotAnAddress_FallsBackToTheRemoteAddress(string forwarded)
        {
            var info = ClientRequestInfo.From(Context(forwardedFor: forwarded));

            Assert.Equal("198.51.100.7", info.IpAddress);
        }

        [Fact]
        public void From_Ipv6Forwarded_IsKeptInItsCanonicalForm()
        {
            var info = ClientRequestInfo.From(Context(forwardedFor: "2001:db8::1"));

            Assert.Equal("2001:db8::1", info.IpAddress);
        }

        [Fact]
        public void From_NoAddressAtAll_ReturnsNullAddress()
        {
            var info = ClientRequestInfo.From(Context(remote: null));

            Assert.Null(info.IpAddress);
        }

        [Fact]
        public void From_UserAgentWithControlCharacters_RemovesThem()
        {
            var info = ClientRequestInfo.From(Context(userAgent: "Mozilla\t5.0\u0007 Test"));

            Assert.Equal("Mozilla5.0 Test", info.Browser);
        }

        [Fact]
        public void From_LongUserAgent_IsCappedToTheColumnSize()
        {
            var info = ClientRequestInfo.From(Context(userAgent: new string('a', 1000)));

            Assert.Equal(AuthenticationLimits.BrowserMaxLength, info.Browser!.Length);
        }

        [Fact]
        public void From_NoUserAgent_ReturnsNullBrowser()
        {
            var info = ClientRequestInfo.From(Context());

            Assert.Null(info.Browser);
        }
    }
}
