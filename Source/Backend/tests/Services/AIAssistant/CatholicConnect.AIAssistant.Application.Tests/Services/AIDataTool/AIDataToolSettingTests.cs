namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for the four data answer settings of <see cref="AIChatSetting"/> and their entries in the AI Settings catalog: the defaults, the clamped setters, the catalog ranges equal to what the setters accept, and that
    /// all four apply live.
    /// </summary>
    public class AIDataToolSettingTests
    {
        /// <summary>The defaults: on, 20 rows, 2 calls, 10 seconds.</summary>
        [Fact]
        public void Defaults_AreOnTwentyTwoTen()
        {
            var setting = new AIChatSetting();

            Assert.True(setting.DataAnswersEnabled);
            Assert.Equal(20, setting.DataToolMaxRows);
            Assert.Equal(2, setting.DataToolMaxCallsPerMessage);
            Assert.Equal(10, setting.DataToolTimeoutSeconds);
        }

        /// <summary>The rows are clamped: below 1 gives the default, above 50 gives 50, in between is kept.</summary>
        [Theory]
        [InlineData(-5, 20)]
        [InlineData(0, 20)]
        [InlineData(1, 1)]
        [InlineData(37, 37)]
        [InlineData(50, 50)]
        [InlineData(51, 50)]
        [InlineData(100000, 50)]
        public void DataToolMaxRows_IsClamped(int value, int expected)
        {
            Assert.Equal(expected, new AIChatSetting { DataToolMaxRows = value }.DataToolMaxRows);
        }

        /// <summary>The calls per message are clamped: below 1 gives the default, above 3 gives 3.</summary>
        [Theory]
        [InlineData(-1, 2)]
        [InlineData(0, 2)]
        [InlineData(1, 1)]
        [InlineData(2, 2)]
        [InlineData(3, 3)]
        [InlineData(4, 3)]
        [InlineData(99, 3)]
        public void DataToolMaxCallsPerMessage_IsClamped(int value, int expected)
        {
            Assert.Equal(expected, new AIChatSetting { DataToolMaxCallsPerMessage = value }.DataToolMaxCallsPerMessage);
        }

        /// <summary>The timeout is clamped: below 1 gives the default, above 30 gives 30.</summary>
        [Theory]
        [InlineData(-1, 10)]
        [InlineData(0, 10)]
        [InlineData(1, 1)]
        [InlineData(30, 30)]
        [InlineData(31, 30)]
        [InlineData(3600, 30)]
        public void DataToolTimeoutSeconds_IsClamped(int value, int expected)
        {
            Assert.Equal(expected, new AIChatSetting { DataToolTimeoutSeconds = value }.DataToolTimeoutSeconds);
        }

        /// <summary>The four settings are in the catalog, in their own group, live, with the ranges of the setters and the class defaults.</summary>
        [Fact]
        public void Catalog_HasTheFourSettings()
        {
            var expected = new Dictionary<string, (string Type, decimal? Min, decimal? Max, string Default)>
            {
                [nameof(AIChatSetting.DataAnswersEnabled)] = (AISettingTypes.Bool, null, null, "true"),
                [nameof(AIChatSetting.DataToolMaxRows)] = (AISettingTypes.Int, 1, 50, "20"),
                [nameof(AIChatSetting.DataToolMaxCallsPerMessage)] = (AISettingTypes.Int, 1, 3, "2"),
                [nameof(AIChatSetting.DataToolTimeoutSeconds)] = (AISettingTypes.Int, 1, 30, "10")
            };

            foreach (var (code, (type, min, max, defaultValue)) in expected)
            {
                var definition = AISettingCatalog.Find(code);
                Assert.NotNull(definition);
                Assert.Equal(AISettingTargets.Chat, definition.Target);
                Assert.Equal(AISettingGroups.DataAnswers, definition.Group);
                Assert.Equal(type, definition.Type);
                Assert.Equal(min, definition.Min);
                Assert.Equal(max, definition.Max);
                Assert.Equal(defaultValue, definition.DefaultValue);
                Assert.True(definition.AppliesLive);
            }
        }

        /// <summary>The catalog accepts the lowest and highest value of each range and refuses one outside it, so the page and the API agree with the setters.</summary>
        [Theory]
        [InlineData(nameof(AIChatSetting.DataToolMaxRows), "1", "50", "0", "51")]
        [InlineData(nameof(AIChatSetting.DataToolMaxCallsPerMessage), "1", "3", "0", "4")]
        [InlineData(nameof(AIChatSetting.DataToolTimeoutSeconds), "1", "30", "0", "31")]
        public void Catalog_Check_AcceptsTheRangeAndRefusesOutside(string code, string low, string high, string below, string above)
        {
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(code, low, out _));
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(code, high, out _));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(code, below, out _));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(code, above, out _));
            Assert.Equal(AISettingCheckOutcome.InvalidValue, AISettingCatalog.Check(code, "many", out _));
        }

        /// <summary>The on/off setting takes true and false only.</summary>
        [Fact]
        public void Catalog_DataAnswersEnabled_TakesAFlag()
        {
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(nameof(AIChatSetting.DataAnswersEnabled), "false", out string canonical));
            Assert.Equal("false", canonical);
            Assert.Equal(AISettingCheckOutcome.InvalidValue, AISettingCatalog.Check(nameof(AIChatSetting.DataAnswersEnabled), "yes", out _));
        }

        /// <summary>The store applies a stored value through the setter, so the clamp holds for a value saved in the database.</summary>
        [Fact]
        public void Apply_StoredValue_GoesThroughTheSetter()
        {
            var setting = new AIChatSetting();

            AISettingCatalog.Apply(setting, new AIRetentionSetting(), AISettingCatalog.Find(nameof(AIChatSetting.DataToolMaxRows))!, "35");
            AISettingCatalog.Apply(setting, new AIRetentionSetting(), AISettingCatalog.Find(nameof(AIChatSetting.DataAnswersEnabled))!, "false");

            Assert.Equal(35, setting.DataToolMaxRows);
            Assert.False(setting.DataAnswersEnabled);
        }
    }
}
