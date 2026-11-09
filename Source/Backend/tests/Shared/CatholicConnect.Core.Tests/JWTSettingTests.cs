namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="JWTSetting"/>: defaults and binding from the JWTSetting configuration section.
    /// </summary>
    public sealed class JWTSettingTests
    {
        [Fact]
        public void New_Setting_HasNoValuesSoNothingIsAssumed()
        {
            var setting = new JWTSetting();

            Assert.Null(setting.SecurityKey);
            Assert.Null(setting.Issuer);
            Assert.Null(setting.Audience);
        }

        [Fact]
        public void New_Setting_TokensLastOneDayLikeTheLegacyPortal()
        {
            Assert.Equal(1440, new JWTSetting().AccessTokenMinutes);
        }

        [Fact]
        public void Bind_ConfigurationSection_FillsTheThreeValues()
        {
            var values = new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = TokenFactory.ValidKey,
                ["JWTSetting:Issuer"] = "CatholicConnect.AuthService",
                ["JWTSetting:Audience"] = "CatholicConnect.Clients"
            };
            IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

            var setting = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();

            Assert.NotNull(setting);
            Assert.Equal(TokenFactory.ValidKey, setting.SecurityKey);
            Assert.Equal("CatholicConnect.AuthService", setting.Issuer);
            Assert.Equal("CatholicConnect.Clients", setting.Audience);
        }

        [Fact]
        public void Bind_MissingSection_GivesNull()
        {
            IConfiguration configuration = new ConfigurationBuilder().Build();

            var setting = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();

            Assert.Null(setting);
        }
    }
}
