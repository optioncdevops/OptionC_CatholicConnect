namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="PasswordResetSetting"/>, <see cref="LoginTransferSetting"/> and <see cref="LoginTransferPortal"/>: the section names, the trimmed values, binding from configuration
    /// and the stored portal numbers.
    /// </summary>
    public class PasswordResetAndLoginTransferSettingTests
    {
        [Fact]
        public void SectionNames_AreTheConfigurationKeys()
        {
            Assert.Equal("PasswordReset", PasswordResetSetting.SectionName);
            Assert.Equal("LoginTransfer", LoginTransferSetting.SectionName);
        }

        [Fact]
        public void Defaults_AreEmptySoAMissingValueIsFoundOnFirstUse()
        {
            Assert.Equal(string.Empty, new PasswordResetSetting().ResetUrl);
            Assert.Equal(string.Empty, new LoginTransferSetting().DioceseUrl);
            Assert.Equal(string.Empty, new LoginTransferSetting().ParishUrl);
        }

        [Fact]
        public void Values_AreTrimmedAndNullBecomesEmpty()
        {
            var reset = new PasswordResetSetting { ResetUrl = "  https://example.org/reset  " };
            var transfer = new LoginTransferSetting { DioceseUrl = " https://d.example.org ", ParishUrl = null! };

            Assert.Equal("https://example.org/reset", reset.ResetUrl);
            Assert.Equal("https://d.example.org", transfer.DioceseUrl);
            Assert.Equal(string.Empty, transfer.ParishUrl);
        }

        [Fact]
        public void Binding_ReadsTheSectionsFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PasswordReset:ResetUrl"] = "https://example.org/reset",
                ["LoginTransfer:DioceseUrl"] = "https://d.example.org/auto-login",
                ["LoginTransfer:ParishUrl"] = "https://p.example.org/auto-login"
            }).Build();

            var reset = configuration.GetSection(PasswordResetSetting.SectionName).Get<PasswordResetSetting>();
            var transfer = configuration.GetSection(LoginTransferSetting.SectionName).Get<LoginTransferSetting>();

            Assert.Equal("https://example.org/reset", reset!.ResetUrl);
            Assert.Equal("https://d.example.org/auto-login", transfer!.DioceseUrl);
            Assert.Equal("https://p.example.org/auto-login", transfer.ParishUrl);
        }

        [Fact]
        public void LoginTransferPortal_ValuesAreTheStoredPortalNumbers()
        {
            Assert.Equal((byte)2, (byte)LoginTransferPortal.Diocese);
            Assert.Equal((byte)3, (byte)LoginTransferPortal.Parish);
        }
    }
}
