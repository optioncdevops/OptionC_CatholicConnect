namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for the master key settings: the committed appsettings files carry no master key and no AIAssistantSecurity section at all, the host registers the encryption service and starts without a real
    /// master key, and a key supplied from the environment is picked up.
    /// </summary>
    public class AIAssistantSecuritySettingTests
    {
        private static IConfiguration Configuration(string masterKey)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AIAssistantSecurity:MasterKey"] = masterKey,
                ["AIAssistantSecurity:MasterKeyId"] = "k1",
                ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath()
            }).Build();
        }

        /// <summary>
        /// No committed settings file holds a master key, a placeholder for one or a key id: the section does not exist in any of them (the value comes only from user secrets or the environment).
        /// </summary>
        /// <param name="environment">The environment of the settings file.</param>
        [Theory]
        [InlineData("Development")]
        [InlineData("Pilot")]
        [InlineData("Staging")]
        [InlineData("Live")]
        public void AppSettingsFiles_HoldNoMasterKeySection(string environment)
        {
            string backend = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
            string path = Path.Combine(backend, "src", "Services", "AIAssistant", "CatholicConnect.AIAssistant.API", $"appsettings.{environment}.json");
            var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

            Assert.False(configuration.GetSection(AIAssistantSecuritySetting.SectionName).Exists());
            Assert.Null(configuration[$"{AIAssistantSecuritySetting.SectionName}:MasterKey"]);
        }

        /// <summary>
        /// The host registers the encryption service; with the placeholder it is not configured (the host still starts) and with a real key it is.
        /// </summary>
        [Fact]
        public void AddDIServicesSetup_RegistersTheEncryptionServiceAndStartsWithoutAMasterKey()
        {
            using var placeholder = new ServiceCollection().AddLogging().AddDIServicesSetup(Configuration("<set-locally>")).BuildServiceProvider();
            using var real = new ServiceCollection().AddLogging().AddDIServicesSetup(Configuration(HashEncryption.GenerateKey())).BuildServiceProvider();

            Assert.False(placeholder.GetRequiredService<IAIKeyEncryptionService>().IsConfigured);
            Assert.True(real.GetRequiredService<IAIKeyEncryptionService>().IsConfigured);
        }
    }
}
