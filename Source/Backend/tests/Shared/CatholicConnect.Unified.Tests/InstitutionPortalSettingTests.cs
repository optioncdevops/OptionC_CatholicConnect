namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="InstitutionPortalSetting"/> (Institutions phase IN2): the section name, empty defaults, trimmed values and binding from configuration.
    /// </summary>
    public class InstitutionPortalSettingTests
    {
        [Fact]
        public void SectionName_IsTheConfigurationKey()
        {
            Assert.Equal("InstitutionPortal", InstitutionPortalSetting.SectionName);
        }

        [Fact]
        public void Defaults_AreEmpty()
        {
            var setting = new InstitutionPortalSetting();

            Assert.Equal(string.Empty, setting.SetPasswordUrl);
            Assert.Equal(string.Empty, setting.SignInUrl);
        }

        [Fact]
        public void Values_AreTrimmedAndNullBecomesEmpty()
        {
            var setting = new InstitutionPortalSetting { SetPasswordUrl = "  https://example.org/set-password ", SignInUrl = null! };

            Assert.Equal("https://example.org/set-password", setting.SetPasswordUrl);
            Assert.Equal(string.Empty, setting.SignInUrl);
        }

        [Fact]
        public void Binding_ReadsTheSectionFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InstitutionPortal:SetPasswordUrl"] = "https://example.org/set-password",
                ["InstitutionPortal:SignInUrl"] = "https://example.org/login"
            }).Build();

            var setting = configuration.GetSection(InstitutionPortalSetting.SectionName).Get<InstitutionPortalSetting>()!;

            Assert.Equal("https://example.org/set-password", setting.SetPasswordUrl);
            Assert.Equal("https://example.org/login", setting.SignInUrl);
        }
    }
}
