namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ReportSetting"/>: the section name, the defaults, the floor of 1 and binding from configuration.
    /// </summary>
    public class ReportSettingTests
    {
        [Fact]
        public void SectionName_IsTheConfigurationKey()
        {
            Assert.Equal("Report", ReportSetting.SectionName);
        }

        [Fact]
        public void Defaults_LimitRowsAndConcurrentRenders()
        {
            var setting = new ReportSetting();

            Assert.Equal(50000, setting.MaxRows);
            Assert.Equal(2, setting.MaxConcurrentRenders);
        }

        [Fact]
        public void Values_BelowOne_BecomeOne()
        {
            var setting = new ReportSetting { MaxRows = 0, MaxConcurrentRenders = -3 };

            Assert.Equal(1, setting.MaxRows);
            Assert.Equal(1, setting.MaxConcurrentRenders);
        }

        [Fact]
        public void Bind_FromConfiguration_ReadsTheSection()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Report:MaxRows"] = "1000", ["Report:MaxConcurrentRenders"] = "4" }).Build();

            var setting = configuration.GetSection(ReportSetting.SectionName).Get<ReportSetting>()!;

            Assert.Equal(1000, setting.MaxRows);
            Assert.Equal(4, setting.MaxConcurrentRenders);
        }
    }
}
