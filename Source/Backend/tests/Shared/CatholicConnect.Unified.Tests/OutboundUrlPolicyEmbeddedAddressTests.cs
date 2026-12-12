namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the IPv6 forms that carry an IPv4 address (NAT64, 6to4, Teredo, IPv4-compatible, IPv4-translated) in <see cref="OutboundUrlPolicy"/>: a private, loopback or metadata IPv4 address
    /// written in one of these forms must not pass as a public address, and a public one stays public.
    /// </summary>
    public class OutboundUrlPolicyEmbeddedAddressTests
    {
        /// <summary>
        /// A table of IPv6 addresses with an embedded IPv4 address: what the embedded address is, whether the address is public and whether it is forbidden even for a local provider.
        /// </summary>
        /// <param name="address">The IPv6 address.</param>
        /// <param name="embedded">The embedded IPv4 address, or null when the form carries none.</param>
        /// <param name="isPublic">Whether a public provider may be called at the address.</param>
        /// <param name="isForbidden">Whether the address is never acceptable.</param>
        [Theory]
        [InlineData("64:ff9b::7f00:1", "127.0.0.1", false, false)]
        [InlineData("64:ff9b::a00:5", "10.0.0.5", false, false)]
        [InlineData("64:ff9b::c0a8:101", "192.168.1.1", false, false)]
        [InlineData("64:ff9b::ac10:1", "172.16.0.1", false, false)]
        [InlineData("64:ff9b::a9fe:a9fe", "169.254.169.254", false, true)]
        [InlineData("64:ff9b::6440:1", "100.64.0.1", false, false)]
        [InlineData("64:ff9b::808:808", "8.8.8.8", true, false)]
        [InlineData("64:ff9b::5db8:d822", "93.184.216.34", true, false)]
        [InlineData("2002:7f00:1::", "127.0.0.1", false, false)]
        [InlineData("2002:a00:5::1", "10.0.0.5", false, false)]
        [InlineData("2002:a9fe:a9fe::", "169.254.169.254", false, true)]
        [InlineData("2002:c0a8:101::", "192.168.1.1", false, false)]
        [InlineData("2002:808:808::1", "8.8.8.8", true, false)]
        [InlineData("::7f00:1", "127.0.0.1", false, false)]
        [InlineData("::a00:5", "10.0.0.5", false, false)]
        [InlineData("::a9fe:a9fe", "169.254.169.254", false, true)]
        [InlineData("::808:808", "8.8.8.8", true, false)]
        [InlineData("::ffff:0:7f00:1", "127.0.0.1", false, false)]
        [InlineData("::ffff:0:a9fe:a9fe", "169.254.169.254", false, true)]
        [InlineData("::ffff:0:808:808", "8.8.8.8", true, false)]
        [InlineData("2001:0:4136:e378:8000:63bf:3fff:fdd2", null, false, false)]
        [InlineData("2001::1", null, false, false)]
        [InlineData("2606:4700:4700::1111", null, true, false)]
        [InlineData("2001:4860:4860::8888", null, true, false)]
        [InlineData("::1", null, false, false)]
        [InlineData("::", null, false, true)]
        [InlineData("fe80::1", null, false, true)]
        [InlineData("fd00::1", null, false, false)]
        public void EmbeddedIPv4_Addresses_AreJudgedByTheEmbeddedAddress(string address, string? embedded, bool isPublic, bool isForbidden)
        {
            var ip = IPAddress.Parse(address);

            Assert.Equal(embedded, OutboundUrlPolicy.GetEmbeddedIPv4(ip)?.ToString());
            Assert.Equal(isPublic, OutboundUrlPolicy.IsPublicAddress(ip));
            Assert.Equal(isForbidden, OutboundUrlPolicy.IsForbiddenAddress(ip));
        }

        /// <summary>
        /// An IPv4 address has no embedded address, and a null address is refused.
        /// </summary>
        [Fact]
        public void GetEmbeddedIPv4_IPv4OrNull_GivesNullOrThrows()
        {
            Assert.Null(OutboundUrlPolicy.GetEmbeddedIPv4(IPAddress.Parse("8.8.8.8")));
            Assert.Throws<ArgumentNullException>(() => OutboundUrlPolicy.GetEmbeddedIPv4(null!));
        }

        /// <summary>
        /// A URL with one of these hosts is refused for a public provider, and the metadata address in NAT64 form is forbidden even for a local provider.
        /// </summary>
        /// <param name="url">The URL.</param>
        /// <param name="allowLocal">Whether a local provider is meant.</param>
        /// <param name="expected">The expected result.</param>
        [Theory]
        [InlineData("https://[64:ff9b::7f00:1]", false, OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[2002:a00:5::]", false, OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[2001::1]", false, OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[64:ff9b::a9fe:a9fe]", true, OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://[64:ff9b::7f00:1]", true, OutboundUrlProblem.None)]
        [InlineData("https://[64:ff9b::808:808]", false, OutboundUrlProblem.None)]
        public void Evaluate_EmbeddedAddressHosts_AreJudgedLikeTheEmbeddedAddress(string url, bool allowLocal, OutboundUrlProblem expected)
        {
            Assert.Equal(expected, OutboundUrlPolicy.Evaluate(url, allowLocal));
        }
    }
}
