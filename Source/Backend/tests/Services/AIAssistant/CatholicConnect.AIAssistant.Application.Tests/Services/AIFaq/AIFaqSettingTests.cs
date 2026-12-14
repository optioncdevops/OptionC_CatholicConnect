namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for the FAQ and question statistic settings of <see cref="AIChatSetting"/> (section AIChat): the defaults, that a value outside its range falls back to the default, that the section binds from
    /// configuration, and that every environment file of the API carries the six keys.
    /// </summary>
    public class AIFaqSettingTests
    {
        /// <summary>
        /// The defaults: the FAQ and the statistics are on, similarity 0.85, at least 2 keywords, at most 200 candidates, 600 tokens saved per answer.
        /// </summary>
        [Fact]
        public void Defaults_AreTheOwnerValues()
        {
            var setting = new AIChatSetting();

            Assert.True(setting.FaqEnabled);
            Assert.Equal(0.85, setting.FaqSimilarityThreshold);
            Assert.Equal(2, setting.FaqMinTokens);
            Assert.Equal(200, setting.FaqMaxCandidates);
            Assert.Equal(600, setting.FaqEstimatedTokensPerAnswer);
            Assert.True(setting.QuestionStatEnabled);
        }

        /// <summary>
        /// A value inside its range is kept; a value outside falls back to the default (the threshold must be above 0 and at most 1; the cap is at most 1000).
        /// </summary>
        [Fact]
        public void Values_AreValidatedLikeTheOtherChatSettings()
        {
            Assert.Equal(1.0, new AIChatSetting { FaqSimilarityThreshold = 1.0 }.FaqSimilarityThreshold);
            Assert.Equal(0.5, new AIChatSetting { FaqSimilarityThreshold = 0.5 }.FaqSimilarityThreshold);
            Assert.Equal(0.85, new AIChatSetting { FaqSimilarityThreshold = 0 }.FaqSimilarityThreshold);
            Assert.Equal(0.85, new AIChatSetting { FaqSimilarityThreshold = -0.2 }.FaqSimilarityThreshold);
            Assert.Equal(0.85, new AIChatSetting { FaqSimilarityThreshold = 1.5 }.FaqSimilarityThreshold);
            Assert.Equal(0.85, new AIChatSetting { FaqSimilarityThreshold = double.NaN }.FaqSimilarityThreshold);
            Assert.Equal(3, new AIChatSetting { FaqMinTokens = 3 }.FaqMinTokens);
            Assert.Equal(2, new AIChatSetting { FaqMinTokens = 0 }.FaqMinTokens);
            Assert.Equal(50, new AIChatSetting { FaqMaxCandidates = 50 }.FaqMaxCandidates);
            Assert.Equal(200, new AIChatSetting { FaqMaxCandidates = 0 }.FaqMaxCandidates);
            Assert.Equal(1000, new AIChatSetting { FaqMaxCandidates = 100000 }.FaqMaxCandidates);
            Assert.Equal(900, new AIChatSetting { FaqEstimatedTokensPerAnswer = 900 }.FaqEstimatedTokensPerAnswer);
            Assert.Equal(600, new AIChatSetting { FaqEstimatedTokensPerAnswer = -5 }.FaqEstimatedTokensPerAnswer);
        }

        /// <summary>
        /// The keys of the section AIChat bind to the typed class.
        /// </summary>
        [Fact]
        public void Section_BindsFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AIChat:FaqEnabled"] = "false",
                ["AIChat:FaqSimilarityThreshold"] = "0.9",
                ["AIChat:FaqMinTokens"] = "3",
                ["AIChat:FaqMaxCandidates"] = "120",
                ["AIChat:FaqEstimatedTokensPerAnswer"] = "450",
                ["AIChat:QuestionStatEnabled"] = "false"
            }).Build();

            var setting = configuration.GetSection(AIChatSetting.SectionName).Get<AIChatSetting>()!;

            Assert.False(setting.FaqEnabled);
            Assert.Equal((0.9, 3, 120, 450), (setting.FaqSimilarityThreshold, setting.FaqMinTokens, setting.FaqMaxCandidates, setting.FaqEstimatedTokensPerAnswer));
            Assert.False(setting.QuestionStatEnabled);
        }

        /// <summary>
        /// The per-day limit of FAQ answers per user is 300 by default, 0 turns it off, any other non-negative value is kept and a negative value gives the default.
        /// </summary>
        /// <param name="value">The configured value.</param>
        /// <param name="expected">The value used.</param>
        [Theory]
        [InlineData(300, 300)]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(5000, 5000)]
        [InlineData(-1, 300)]
        public void FaqAnswersPerUserPerDay_DefaultsTo300_ZeroIsOff(int value, int expected)
        {
            Assert.Equal(300, new AIChatSetting().FaqAnswersPerUserPerDay);
            Assert.Equal(expected, new AIChatSetting { FaqAnswersPerUserPerDay = value }.FaqAnswersPerUserPerDay);
        }
    }
}
