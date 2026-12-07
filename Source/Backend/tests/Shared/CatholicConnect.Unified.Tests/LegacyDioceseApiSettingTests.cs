namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseApiSetting"/>: the section name, the defaults, the trimmed address without a trailing slash, the
    /// trimmed key, and binding from configuration (the diocese link is not a setting since owner decision O15: an old Dioceses key is ignored).
    /// </summary>
    public class LegacyDioceseApiSettingTests
    {
        [Fact]
        public void SectionName_IsTheConfigurationKey()
        {
            Assert.Equal("LegacyDioceseApi", LegacyDioceseApiSetting.SectionName);
        }

        [Fact]
        public void Defaults_AreNotConfigured()
        {
            var setting = new LegacyDioceseApiSetting();

            Assert.Equal(string.Empty, setting.BaseUrl);
            Assert.Equal(string.Empty, setting.SigningKey);
            Assert.Equal(280, setting.TimeoutSeconds);
            Assert.Equal(10, setting.TokenMinutes);
        }

        [Theory]
        [InlineData(" http://localhost:5012/ ", "http://localhost:5012")]
        [InlineData("http://legacy.test//", "http://legacy.test")]
        [InlineData(null, "")]
        public void BaseUrl_IsTrimmedWithoutATrailingSlash(string? value, string expected)
        {
            Assert.Equal(expected, new LegacyDioceseApiSetting { BaseUrl = value! }.BaseUrl);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(10, 10)]
        [InlineData(1440, 60)]
        public void TokenMinutes_IsHeldBetweenOneAndSixty(int value, int expected)
        {
            Assert.Equal(expected, new LegacyDioceseApiSetting { TokenMinutes = value }.TokenMinutes);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(15, 15)]
        [InlineData(60, 60)]
        [InlineData(500, 60)]
        public void SyncTimeoutSeconds_DefaultsToFifteenAndIsHeldBetweenOneAndSixty(int value, int expected)
        {
            Assert.Equal(15, new LegacyDioceseApiSetting().SyncTimeoutSeconds);
            Assert.Equal(expected, new LegacyDioceseApiSetting { SyncTimeoutSeconds = value }.SyncTimeoutSeconds);
        }

        [Fact]
        public void SigningKey_IsTrimmedAndNullBecomesEmpty()
        {
            Assert.Equal("key", new LegacyDioceseApiSetting { SigningKey = "  key " }.SigningKey);
            Assert.Equal(string.Empty, new LegacyDioceseApiSetting { SigningKey = null! }.SigningKey);
        }

        [Fact]
        public void SyncSigningKey_IsTrimmedAndNullBecomesEmpty()
        {
            Assert.Equal("sync", new LegacyDioceseApiSetting { SyncSigningKey = "  sync " }.SyncSigningKey);
            Assert.Equal(string.Empty, new LegacyDioceseApiSetting { SyncSigningKey = null! }.SyncSigningKey);
            Assert.Equal(string.Empty, new LegacyDioceseApiSetting().SyncSigningKey);
        }

        [Fact]
        public void QueueSettings_HaveTheirDefaults()
        {
            var setting = new LegacyDioceseApiSetting();

            Assert.Equal((10, 20, 10, 15), (setting.QueueIntervalSeconds, setting.QueueBatchSize, setting.QueueMaxAttempts, setting.RemovedUsersSweepMinutes));
        }

        [Theory]
        [InlineData(0, 1, 0, 1, 0, 1, 0, 1)]
        [InlineData(5000, 3600, 500, 200, 500, 100, 5000, 1440)]
        [InlineData(30, 30, 50, 50, 20, 20, 60, 60)]
        public void QueueSettings_AreHeldInTheirRanges(int interval, int expectedInterval, int batch, int expectedBatch, int attempts, int expectedAttempts, int sweep, int expectedSweep)
        {
            var setting = new LegacyDioceseApiSetting { QueueIntervalSeconds = interval, QueueBatchSize = batch, QueueMaxAttempts = attempts, RemovedUsersSweepMinutes = sweep };

            Assert.Equal((expectedInterval, expectedBatch, expectedAttempts, expectedSweep), (setting.QueueIntervalSeconds, setting.QueueBatchSize, setting.QueueMaxAttempts, setting.RemovedUsersSweepMinutes));
        }

        [Fact]
        public void Binding_ReadsTheSettingsAndIgnoresAnOldDioceseMap()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LegacyDioceseApi:BaseUrl"] = "http://legacy.test/",
                ["LegacyDioceseApi:TimeoutSeconds"] = "30",
                ["LegacyDioceseApi:TokenMinutes"] = "5",
                ["LegacyDioceseApi:SigningKey"] = " key ",
                ["LegacyDioceseApi:SyncSigningKey"] = " sync ",
                ["LegacyDioceseApi:QueueIntervalSeconds"] = "3",
                ["LegacyDioceseApi:QueueBatchSize"] = "7",
                ["LegacyDioceseApi:QueueMaxAttempts"] = "6",
                ["LegacyDioceseApi:RemovedUsersSweepMinutes"] = "2",
                ["LegacyDioceseApi:Dioceses:12:LegacyDioceseId"] = "6",
                ["LegacyDioceseApi:Dioceses:12:LegacyUserId"] = "900"
            }).Build();

            var setting = configuration.GetSection(LegacyDioceseApiSetting.SectionName).Get<LegacyDioceseApiSetting>()!;

            Assert.Equal("http://legacy.test", setting.BaseUrl);
            Assert.Equal(30, setting.TimeoutSeconds);
            Assert.Equal(5, setting.TokenMinutes);
            Assert.Equal("key", setting.SigningKey);
            Assert.Equal("sync", setting.SyncSigningKey);
            Assert.Equal((3, 7, 6, 2), (setting.QueueIntervalSeconds, setting.QueueBatchSize, setting.QueueMaxAttempts, setting.RemovedUsersSweepMinutes));
            Assert.DoesNotContain(typeof(LegacyDioceseApiSetting).GetProperties(), property => property.Name == "Dioceses");
        }
    }
}
