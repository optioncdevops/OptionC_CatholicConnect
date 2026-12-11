namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for the four automatic FAQ settings of <see cref="AIChatSetting"/>: the defaults, the normalisation of a wrong value and the entries of the AI Settings catalog (staff editable, applied live).
    /// </summary>
    public class AIFaqAutoLearnSettingTests
    {
        /// <summary>
        /// The defaults: on, three asks, every 30 minutes, 20 questions per run.
        /// </summary>
        [Fact]
        public void Defaults_AreOnThreeAsksThirtyMinutesTwentyQuestions()
        {
            var setting = new AIChatSetting();

            Assert.Equal((true, 3, 30, 20), (setting.FaqAutoLearnEnabled, setting.FaqAutoLearnMinAsks, setting.FaqAutoLearnIntervalMinutes, setting.FaqAutoLearnBatchSize));
        }

        /// <summary>
        /// A value outside the range is normalised in the setter: below the minimum gives the default, above the maximum gives the maximum.
        /// </summary>
        /// <param name="value">The value given.</param>
        /// <param name="minAsks">The expected minimum asks.</param>
        /// <param name="interval">The expected interval.</param>
        /// <param name="batch">The expected batch size.</param>
        [Theory]
        [InlineData(-5, 3, 30, 20)]
        [InlineData(0, 3, 30, 20)]
        [InlineData(1, 3, 30, 1)]
        [InlineData(2, 2, 30, 2)]
        [InlineData(5, 5, 5, 5)]
        [InlineData(100, 100, 100, 100)]
        [InlineData(101, 101, 101, 100)]
        [InlineData(5000, 1000, 1440, 100)]
        public void Setters_NormaliseAWrongValue(int value, int minAsks, int interval, int batch)
        {
            var setting = new AIChatSetting { FaqAutoLearnMinAsks = value, FaqAutoLearnIntervalMinutes = value, FaqAutoLearnBatchSize = value };

            Assert.Equal((minAsks, interval, batch), (setting.FaqAutoLearnMinAsks, setting.FaqAutoLearnIntervalMinutes, setting.FaqAutoLearnBatchSize));
        }

        /// <summary>
        /// The four settings are in the catalog of the AI Settings page, in the FAQ group, applied live, with the ranges and defaults of the settings class.
        /// </summary>
        [Fact]
        public void Catalog_HoldsTheFourSettings_LiveAndWithTheRangesOfTheClass()
        {
            var enabled = AISettingCatalog.Find(nameof(AIChatSetting.FaqAutoLearnEnabled))!;
            var minAsks = AISettingCatalog.Find(nameof(AIChatSetting.FaqAutoLearnMinAsks))!;
            var interval = AISettingCatalog.Find(nameof(AIChatSetting.FaqAutoLearnIntervalMinutes))!;
            var batch = AISettingCatalog.Find(nameof(AIChatSetting.FaqAutoLearnBatchSize))!;

            AISettingDefinition[] all = [enabled, minAsks, interval, batch];
            Assert.All(all, item => Assert.True(item.AppliesLive));
            Assert.All(all, item => Assert.Equal((AISettingGroups.Faq, AISettingTargets.Chat), (item.Group, item.Target)));
            Assert.Equal((AISettingTypes.Bool, "true"), (enabled.Type, enabled.DefaultValue));
            Assert.Equal((2m, 1000m, "3"), (minAsks.Min, minAsks.Max, minAsks.DefaultValue));
            Assert.Equal((5m, 1440m, "30"), (interval.Min, interval.Max, interval.DefaultValue));
            Assert.Equal((1m, 100m, "20"), (batch.Min, batch.Max, batch.DefaultValue));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(nameof(AIChatSetting.FaqAutoLearnMinAsks), "1", out _));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(nameof(AIChatSetting.FaqAutoLearnIntervalMinutes), "4", out _));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(nameof(AIChatSetting.FaqAutoLearnBatchSize), "101", out _));
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(nameof(AIChatSetting.FaqAutoLearnEnabled), "false", out string canonical));
            Assert.Equal("false", canonical);
        }
    }
}
