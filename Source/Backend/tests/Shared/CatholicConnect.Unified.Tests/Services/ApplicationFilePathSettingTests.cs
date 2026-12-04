namespace CatholicConnect.Unified.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="ApplicationFilePathSetting"/>: the typed binding of the "ApplicationFilePath" section.
    /// </summary>
    public class ApplicationFilePathSettingTests
    {
        [Fact]
        public void SectionName_Constant_IsApplicationFilePath()
        {
            Assert.Equal("ApplicationFilePath", ApplicationFilePathSetting.SectionName);
        }

        [Fact]
        public void New_NoValues_HasNoDefaultFolder()
        {
            Assert.Equal(string.Empty, new ApplicationFilePathSetting().DocBasePath);
            Assert.Equal(string.Empty, new ApplicationFilePathSetting().PortalFolder);
        }

        [Fact]
        public void Bind_DocBasePathKey_FillsTheDocBasePathProperty()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = "D:\\files\\grant" })
                .Build();

            var setting = configuration.GetSection(ApplicationFilePathSetting.SectionName).Get<ApplicationFilePathSetting>();

            Assert.NotNull(setting);
            Assert.Equal("D:\\files\\grant", setting.DocBasePath);
        }

        [Fact]
        public void Bind_PropertyNameInsteadOfTheKey_IsNotUsed()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:DocBasePath"] = "D:\\wrong" })
                .Build();

            var setting = configuration.GetSection(ApplicationFilePathSetting.SectionName).Get<ApplicationFilePathSetting>();

            Assert.NotNull(setting);
            Assert.Equal(string.Empty, setting.DocBasePath);
        }
    }
}
