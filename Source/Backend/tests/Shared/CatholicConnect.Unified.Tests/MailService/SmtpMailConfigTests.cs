namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for <see cref="SmtpMailConfig"/>: defaults and the derived flags of the SMTPMailConfig section.
    /// </summary>
    public class SmtpMailConfigTests
    {
        [Fact]
        public void New_NoValues_HasSafeDefaults()
        {
            var config = new SmtpMailConfig();

            Assert.Equal("SMTPMailConfig", SmtpMailConfig.SectionName);
            Assert.Equal("0", config.SendMailFlag);
            Assert.Equal("587", config.SMTPPort);
            Assert.Equal("Catholic Connect", config.DisplayName);
            Assert.Equal("1", config.IsSSLEnabled);
            Assert.Equal(string.Empty, config.SMTPServer);
            Assert.Equal(string.Empty, config.MUserName);
            Assert.Equal(string.Empty, config.MPassword);
            Assert.Equal(string.Empty, config.ContactUsMailId);
            Assert.Equal(string.Empty, config.CCMailId);
            Assert.Equal(string.Empty, config.LoginURL);
        }

        [Fact]
        public void New_NoValues_SendsNothingAndIsNotConfigured()
        {
            var config = new SmtpMailConfig();

            Assert.False(config.IsSendEnabled);
            Assert.False(config.IsConfigured);
        }

        [Theory]
        [InlineData("1", true)]
        [InlineData(" 1 ", true)]
        [InlineData("0", false)]
        [InlineData("", false)]
        [InlineData("true", false)]
        [InlineData("2", false)]
        [InlineData("11", false)]
        public void IsSendEnabled_Flag_IsTrueOnlyForOne(string flag, bool expected)
        {
            var config = new SmtpMailConfig { SendMailFlag = flag };

            Assert.Equal(expected, config.IsSendEnabled);
        }

        [Fact]
        public void IsSendEnabled_NullFlag_IsFalse()
        {
            var config = new SmtpMailConfig { SendMailFlag = null! };

            Assert.False(config.IsSendEnabled);
        }

        [Theory]
        [InlineData("smtp.example.org", "sender@example.org", true)]
        [InlineData("", "sender@example.org", false)]
        [InlineData("   ", "sender@example.org", false)]
        [InlineData("smtp.example.org", "", false)]
        [InlineData("smtp.example.org", "  ", false)]
        [InlineData("", "", false)]
        public void IsConfigured_ServerAndUser_NeedsBoth(string server, string userName, bool expected)
        {
            var config = new SmtpMailConfig { SMTPServer = server, MUserName = userName };

            Assert.Equal(expected, config.IsConfigured);
        }

        [Theory]
        [InlineData("1", true)]
        [InlineData(" 1", true)]
        [InlineData("0", false)]
        [InlineData("", false)]
        [InlineData("yes", false)]
        public void UseSsl_Flag_IsTrueOnlyForOne(string flag, bool expected)
        {
            var config = new SmtpMailConfig { IsSSLEnabled = flag };

            Assert.Equal(expected, config.UseSsl);
        }

        [Fact]
        public void UseSsl_NullFlag_IsFalse()
        {
            var config = new SmtpMailConfig { IsSSLEnabled = null! };

            Assert.False(config.UseSsl);
        }

        [Theory]
        [InlineData("587", 587)]
        [InlineData("25", 25)]
        [InlineData("2525", 2525)]
        [InlineData("0", 587)]
        [InlineData("-1", 587)]
        [InlineData("abc", 587)]
        [InlineData("", 587)]
        [InlineData(" 25", 587)]
        [InlineData("99999999999", 587)]
        public void PortNumber_Text_IsThePositiveNumberOrTheDefault(string port, int expected)
        {
            var config = new SmtpMailConfig { SMTPPort = port };

            Assert.Equal(expected, config.PortNumber);
        }
    }
}
