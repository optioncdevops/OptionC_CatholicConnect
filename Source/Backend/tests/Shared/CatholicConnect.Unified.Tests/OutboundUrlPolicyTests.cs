namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="OutboundUrlPolicy"/>, the server-side request forgery guard of the provider base URL: a table of acceptable and refused URLs for a public provider and for a local one,
    /// including every odd spelling of the loopback address and the cloud metadata address.
    /// </summary>
    public class OutboundUrlPolicyTests
    {
        /// <summary>
        /// A public provider needs https and a public target; the table lists what is accepted and the first problem of everything else.
        /// </summary>
        /// <param name="url">The URL under test.</param>
        /// <param name="expected">The expected result.</param>
        [Theory]
        [InlineData("https://api.anthropic.com", OutboundUrlProblem.None)]
        [InlineData("https://api.openai.com/v1", OutboundUrlProblem.None)]
        [InlineData("  https://generativelanguage.googleapis.com/v1beta  ", OutboundUrlProblem.None)]
        [InlineData("https://8.8.8.8", OutboundUrlProblem.None)]
        [InlineData("https://[2606:4700:4700::1111]", OutboundUrlProblem.None)]
        [InlineData("https://172.32.0.1", OutboundUrlProblem.None)]
        [InlineData("https://172.15.0.1", OutboundUrlProblem.None)]
        [InlineData("", OutboundUrlProblem.Missing)]
        [InlineData("   ", OutboundUrlProblem.Missing)]
        [InlineData("not a url", OutboundUrlProblem.NotAbsolute)]
        [InlineData("api.openai.com/v1", OutboundUrlProblem.NotAbsolute)]
        [InlineData("ftp://example.com", OutboundUrlProblem.UnsupportedScheme)]
        [InlineData("file:///etc/passwd", OutboundUrlProblem.UnsupportedScheme)]
        [InlineData("gopher://example.com", OutboundUrlProblem.UnsupportedScheme)]
        [InlineData("http://api.openai.com", OutboundUrlProblem.NotHttps)]
        [InlineData("https://user:secret@example.com", OutboundUrlProblem.HasCredentials)]
        [InlineData("https://user@example.com", OutboundUrlProblem.HasCredentials)]
        [InlineData("https://example.com/v1?key=1", OutboundUrlProblem.HasQueryOrFragment)]
        [InlineData("https://example.com/v1#part", OutboundUrlProblem.HasQueryOrFragment)]
        [InlineData("https://localhost", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://LOCALHOST:8443/v1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://localhost.", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://app.localhost", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://127.0.0.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://127.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://127.255.255.254", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://2130706433", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://0x7f000001", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://0177.0.0.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://10.0.0.5", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://172.16.0.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://172.31.255.255", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://192.168.1.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://100.64.0.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://198.18.0.1", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[::1]", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[fd00::1]", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[fc00::1]", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[::ffff:127.0.0.1]", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://[::ffff:10.1.2.3]", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://intranet-server", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://service.internal", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://printer.local", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://nas.lan", OutboundUrlProblem.NotPublicAddress)]
        [InlineData("https://169.254.169.254/latest/meta-data", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://169.254.0.1", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://[fe80::1]", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://[::ffff:169.254.169.254]", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://0.0.0.0", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://[::]", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://255.255.255.255", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://224.0.0.1", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://metadata.google.internal", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://metadata", OutboundUrlProblem.ForbiddenAddress)]
        public void Evaluate_PublicProvider_FollowsTheTable(string url, OutboundUrlProblem expected)
        {
            Assert.Equal(expected, OutboundUrlPolicy.Evaluate(url, allowLocal: false));
        }

        /// <summary>
        /// A local provider may use http and a loopback, private or local-network target, but never a link-local, metadata, unspecified or multicast address, and the other shape rules still apply.
        /// </summary>
        /// <param name="url">The URL under test.</param>
        /// <param name="expected">The expected result.</param>
        [Theory]
        [InlineData("http://localhost:11434", OutboundUrlProblem.None)]
        [InlineData("http://127.0.0.1:8080/v1", OutboundUrlProblem.None)]
        [InlineData("https://10.0.0.5", OutboundUrlProblem.None)]
        [InlineData("http://192.168.1.10:8080/v1", OutboundUrlProblem.None)]
        [InlineData("http://modelserver", OutboundUrlProblem.None)]
        [InlineData("http://gpu.lan:8000", OutboundUrlProblem.None)]
        [InlineData("https://api.example.com", OutboundUrlProblem.None)]
        [InlineData("http://[::1]:11434", OutboundUrlProblem.None)]
        [InlineData("http://169.254.169.254", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("https://169.254.169.254", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("http://metadata.google.internal", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("http://[fe80::1]", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("http://0.0.0.0", OutboundUrlProblem.ForbiddenAddress)]
        [InlineData("ftp://localhost", OutboundUrlProblem.UnsupportedScheme)]
        [InlineData("http://user:pw@localhost", OutboundUrlProblem.HasCredentials)]
        [InlineData("http://localhost/v1?x=1", OutboundUrlProblem.HasQueryOrFragment)]
        [InlineData("", OutboundUrlProblem.Missing)]
        public void Evaluate_LocalProvider_FollowsTheTable(string url, OutboundUrlProblem expected)
        {
            Assert.Equal(expected, OutboundUrlPolicy.Evaluate(url, allowLocal: true));
        }

        /// <summary>
        /// A null URL is missing.
        /// </summary>
        [Fact]
        public void Evaluate_Null_IsMissing()
        {
            Assert.Equal(OutboundUrlProblem.Missing, OutboundUrlPolicy.Evaluate(null, allowLocal: false));
        }

        /// <summary>
        /// The address check the adapter runs after it resolved a host name: public addresses pass, private, loopback and link-local ones do not.
        /// </summary>
        /// <param name="address">The address text.</param>
        /// <param name="isPublic">Whether it is a public address.</param>
        /// <param name="isForbidden">Whether it is forbidden even for a local provider.</param>
        [Theory]
        [InlineData("8.8.8.8", true, false)]
        [InlineData("1.1.1.1", true, false)]
        [InlineData("2606:4700:4700::1111", true, false)]
        [InlineData("127.0.0.1", false, false)]
        [InlineData("10.20.30.40", false, false)]
        [InlineData("192.168.0.1", false, false)]
        [InlineData("::1", false, false)]
        [InlineData("::ffff:192.168.0.1", false, false)]
        [InlineData("169.254.169.254", false, true)]
        [InlineData("::ffff:169.254.169.254", false, true)]
        [InlineData("fe80::1", false, true)]
        [InlineData("0.0.0.0", false, true)]
        [InlineData("239.1.1.1", false, true)]
        public void AddressChecks_ClassifyAResolvedAddress(string address, bool isPublic, bool isForbidden)
        {
            var ip = IPAddress.Parse(address);

            Assert.Equal(isPublic, OutboundUrlPolicy.IsPublicAddress(ip));
            Assert.Equal(isForbidden, OutboundUrlPolicy.IsForbiddenAddress(ip));
        }

        /// <summary>
        /// A null address is a programming error.
        /// </summary>
        [Fact]
        public void AddressChecks_Null_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => OutboundUrlPolicy.IsPublicAddress(null!));
            Assert.Throws<ArgumentNullException>(() => OutboundUrlPolicy.IsForbiddenAddress(null!));
        }
    }
}
