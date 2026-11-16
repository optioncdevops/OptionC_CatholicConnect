namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="EventPortalSetting"/>: the section name, the empty default, the trimmed value and binding from configuration.
    /// </summary>
    public class EventPortalSettingTests
    {
        [Fact]
        public void SectionName_IsTheConfigurationKey()
        {
            Assert.Equal("EventPortal", EventPortalSetting.SectionName);
        }

        [Fact]
        public void Default_IsEmptySoAMissingValueIsFoundOnFirstUse()
        {
            Assert.Equal(string.Empty, new EventPortalSetting().PublicBaseUrl);
        }

        [Fact]
        public void Value_IsTrimmedAndNullBecomesEmpty()
        {
            Assert.Equal("https://events.example.org/", new EventPortalSetting { PublicBaseUrl = "  https://events.example.org/  " }.PublicBaseUrl);
            Assert.Equal(string.Empty, new EventPortalSetting { PublicBaseUrl = null! }.PublicBaseUrl);
        }

        [Fact]
        public void Binding_ReadsTheSectionFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["EventPortal:PublicBaseUrl"] = "https://events.example.org/" }).Build();

            var setting = configuration.GetSection(EventPortalSetting.SectionName).Get<EventPortalSetting>();

            Assert.Equal("https://events.example.org/", setting!.PublicBaseUrl);
        }
    }
}
