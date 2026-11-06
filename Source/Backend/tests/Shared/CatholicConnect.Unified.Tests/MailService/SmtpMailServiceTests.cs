namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for <see cref="SmtpMailService"/>. No test sends real mail or opens a network connection: sending is switched off,
    /// the configuration is incomplete, or an address is invalid, so the service stops before an SMTP client is created.
    /// </summary>
    public class SmtpMailServiceTests
    {
        [Fact]
        public async Task SendMailAsync_SendingSwitchedOff_ReturnsFalseAndLogsTheSkipWithTheRecipient()
        {
            var logger = new RecordingLogger<SmtpMailService>();
            var service = Create(new SmtpMailConfig { SendMailFlag = "0", SMTPServer = "smtp.example.org", MUserName = "sender@example.org" }, logger);

            bool sent = await service.SendMailAsync("Subject", "<p>Body</p>", "to@example.org");

            Assert.False(sent);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Information, entry.Level);
            Assert.Equal(SmtpLogMessages.SendSkipped.Replace("{To}", "to@example.org", StringComparison.Ordinal), entry.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("true")]
        [InlineData("2")]
        [InlineData(" 0 ")]
        public async Task SendMailAsync_FlagThatIsNotOne_ReturnsFalseAndLogsTheSkip(string flag)
        {
            var logger = new RecordingLogger<SmtpMailService>();
            var service = Create(new SmtpMailConfig { SendMailFlag = flag }, logger);

            Assert.False(await service.SendMailAsync("Subject", "Body", "to@example.org"));
            Assert.Equal(LogLevel.Information, Assert.Single(logger.Entries).Level);
        }

        [Theory]
        [InlineData("", "sender@example.org")]
        [InlineData("   ", "sender@example.org")]
        [InlineData("smtp.example.org", "")]
        [InlineData("smtp.example.org", "   ")]
        [InlineData("", "")]
        public async Task SendMailAsync_SendingOnButNotConfigured_ReturnsFalseAndLogsAWarning(string server, string userName)
        {
            var logger = new RecordingLogger<SmtpMailService>();
            var service = Create(new SmtpMailConfig { SendMailFlag = "1", SMTPServer = server, MUserName = userName }, logger);

            bool sent = await service.SendMailAsync("Subject", "Body", "to@example.org");

            Assert.False(sent);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(SmtpLogMessages.NotConfigured, entry.Message);
        }

        [Fact]
        public async Task SendMailAsync_InvalidRecipientAddress_TriesTwiceThenReturnsFalse()
        {
            var logger = new RecordingLogger<SmtpMailService>();
            var service = Create(CreateEnabledConfig(), logger);

            bool sent = await service.SendMailAsync("Subject", "Body", "this is not an address");

            Assert.False(sent);
            Assert.Equal(2, logger.Entries.Count);
            Assert.All(logger.Entries, entry =>
            {
                Assert.Equal(LogLevel.Error, entry.Level);
                Assert.Equal(SmtpLogMessages.SendFailed, entry.Message);
                Assert.IsType<FormatException>(entry.Exception);
            });
        }

        [Fact]
        public async Task SendMailAsync_InvalidSenderAddress_TriesTwiceThenReturnsFalse()
        {
            var logger = new RecordingLogger<SmtpMailService>();
            var config = CreateEnabledConfig();
            config.MUserName = "not-a-mail-address";
            var service = Create(config, logger);

            bool sent = await service.SendMailAsync("Subject", "Body", "to@example.org");

            Assert.False(sent);
            Assert.Equal(2, logger.Entries.Count);
            Assert.All(logger.Entries, entry => Assert.Equal(SmtpLogMessages.SendFailed, entry.Message));
        }

        [Fact]
        public async Task SendMailAsync_InvalidBlindCopyAddress_ReturnsFalse()
        {
            var service = Create(CreateEnabledConfig(), new RecordingLogger<SmtpMailService>());

            Assert.False(await service.SendMailAsync("Subject", "Body", "to@example.org", string.Empty, string.Empty, "bad bcc"));
        }

        [Fact]
        public async Task SendMailAsync_InvalidConfiguredCopyAddress_ReturnsFalse()
        {
            var config = CreateEnabledConfig();
            config.CCMailId = "bad cc";
            var service = Create(config, new RecordingLogger<SmtpMailService>());

            Assert.False(await service.SendMailAsync("Subject", "Body", "to@example.org"));
        }

        [Fact]
        public void FormatMailContent_Content_IsWrappedInTheShellWithTheContactAddress()
        {
            var service = Create(new SmtpMailConfig { ContactUsMailId = "info@sdb.example.org" }, new RecordingLogger<SmtpMailService>());

            string html = service.FormatMailContent("<p>Hello</p>");

            Assert.Equal(MailContents.BrandedShell("<p>Hello</p>", "info@sdb.example.org"), html);
            Assert.Contains("<p>Hello</p>", html, StringComparison.Ordinal);
            Assert.Contains("info@sdb.example.org", html, StringComparison.Ordinal);
        }

        [Fact]
        public void FormatMailContent_NoContactAddress_UsesTheNoReplyAddress()
        {
            var service = Create(new SmtpMailConfig(), new RecordingLogger<SmtpMailService>());

            Assert.Contains("noreply@example.com", service.FormatMailContent("x"), StringComparison.Ordinal);
        }

        private static SmtpMailService Create(SmtpMailConfig config, RecordingLogger<SmtpMailService> logger)
        {
            return new SmtpMailService(Options.Create(config), logger);
        }

        private static SmtpMailConfig CreateEnabledConfig()
        {
            return new SmtpMailConfig
            {
                SendMailFlag = "1",
                SMTPServer = "smtp.invalid.example",
                MUserName = "sender@example.org",
                DisplayName = "Catholic Connect"
            };
        }
    }
}
