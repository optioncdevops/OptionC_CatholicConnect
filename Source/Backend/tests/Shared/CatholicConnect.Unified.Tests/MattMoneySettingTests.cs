namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="MattMoneySetting"/>: the section name, the empty default (no provider), the trimmed address that ends with a slash and binding from configuration.
    /// </summary>
    public class MattMoneySettingTests
    {
        [Fact]
        public void SectionName_IsTheConfigurationKey()
        {
            Assert.Equal("MattMoney", MattMoneySetting.SectionName);
        }

        [Fact]
        public void Default_IsEmptyAndNotConfigured()
        {
            var setting = new MattMoneySetting();

            Assert.Equal(string.Empty, setting.BaseUrl);
            Assert.False(setting.IsConfigured);
        }

        [Theory]
        [InlineData("  https://mm.example.org  ", "https://mm.example.org/")]
        [InlineData("https://mm.example.org/", "https://mm.example.org/")]
        [InlineData("   ", "")]
        [InlineData(null, "")]
        public void BaseUrl_IsTrimmedAndEndsWithASlash(string? value, string expected)
        {
            Assert.Equal(expected, new MattMoneySetting { BaseUrl = value! }.BaseUrl);
        }

        [Fact]
        public void Binding_ReadsTheSectionFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["MattMoney:BaseUrl"] = "https://mm.example.org" }).Build();

            var setting = configuration.GetSection(MattMoneySetting.SectionName).Get<MattMoneySetting>();

            Assert.NotNull(setting);
            Assert.True(setting.IsConfigured);
            Assert.Equal("https://mm.example.org/", setting.BaseUrl);
        }
    }
}
