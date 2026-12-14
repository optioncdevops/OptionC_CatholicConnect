namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the stage 4 token-saving settings of <see cref="AIChatSetting"/> (section AIChat): the defaults, that a value outside its range falls back to the default (0 turns a per-day limit off), that the
    /// section binds from configuration, and that every settings file of the API carries the keys with the owner values and no secret.
    /// </summary>
    public class AIChatSavingsSettingTests
    {
        /// <summary>
        /// The defaults: six earlier messages, 300 characters for an older message, a 4000-character history budget, concise answers of about 120 words, 200 messages per user and 2000 model calls per account
        /// a day, a cache minimum of 1024 tokens.
        /// </summary>
        [Fact]
        public void Defaults_AreTheOwnerValues()
        {
            var setting = new AIChatSetting();

            Assert.Equal(6, setting.HistoryMessages);
            Assert.Equal(300, setting.HistoryOlderMessageChars);
            Assert.Equal(4000, setting.HistoryMaxChars);
            Assert.True(setting.ConciseAnswers);
            Assert.Equal(120, setting.ConciseWordLimit);
            Assert.Equal(200, setting.MessagesPerUserPerDay);
            Assert.Equal(2000, setting.ModelCallsPerAccountPerDay);
            Assert.Equal(1024, setting.CacheMinPrefixTokens);
            Assert.Equal(1024, setting.MaxOutputTokens);
        }

        /// <summary>
        /// A value inside its range is kept; a value outside falls back to the default, like the other chat settings; 0 is a real value for the two per-day limits (the limit is off).
        /// </summary>
        [Fact]
        public void Values_AreValidatedLikeTheOtherChatSettings()
        {
            Assert.Equal(8, new AIChatSetting { HistoryMessages = 8 }.HistoryMessages);
            Assert.Equal(6, new AIChatSetting { HistoryMessages = 1 }.HistoryMessages);
            Assert.Equal(200, new AIChatSetting { HistoryOlderMessageChars = 200 }.HistoryOlderMessageChars);
            Assert.Equal(300, new AIChatSetting { HistoryOlderMessageChars = 49 }.HistoryOlderMessageChars);
            Assert.Equal(300, new AIChatSetting { HistoryOlderMessageChars = -1 }.HistoryOlderMessageChars);
            Assert.Equal(50, new AIChatSetting { HistoryOlderMessageChars = 50 }.HistoryOlderMessageChars);
            Assert.Equal(6000, new AIChatSetting { HistoryMaxChars = 6000 }.HistoryMaxChars);
            Assert.Equal(4000, new AIChatSetting { HistoryMaxChars = 199 }.HistoryMaxChars);
            Assert.Equal(200, new AIChatSetting { HistoryMaxChars = 200 }.HistoryMaxChars);
            Assert.False(new AIChatSetting { ConciseAnswers = false }.ConciseAnswers);
            Assert.Equal(80, new AIChatSetting { ConciseWordLimit = 80 }.ConciseWordLimit);
            Assert.Equal(120, new AIChatSetting { ConciseWordLimit = 19 }.ConciseWordLimit);
            Assert.Equal(120, new AIChatSetting { ConciseWordLimit = 0 }.ConciseWordLimit);
            Assert.Equal(0, new AIChatSetting { MessagesPerUserPerDay = 0 }.MessagesPerUserPerDay);
            Assert.Equal(50, new AIChatSetting { MessagesPerUserPerDay = 50 }.MessagesPerUserPerDay);
            Assert.Equal(200, new AIChatSetting { MessagesPerUserPerDay = -1 }.MessagesPerUserPerDay);
            Assert.Equal(0, new AIChatSetting { ModelCallsPerAccountPerDay = 0 }.ModelCallsPerAccountPerDay);
            Assert.Equal(500, new AIChatSetting { ModelCallsPerAccountPerDay = 500 }.ModelCallsPerAccountPerDay);
            Assert.Equal(2000, new AIChatSetting { ModelCallsPerAccountPerDay = -7 }.ModelCallsPerAccountPerDay);
            Assert.Equal(2048, new AIChatSetting { CacheMinPrefixTokens = 2048 }.CacheMinPrefixTokens);
            Assert.Equal(1024, new AIChatSetting { CacheMinPrefixTokens = 0 }.CacheMinPrefixTokens);
            Assert.Equal(1024, new AIChatSetting { CacheMinPrefixTokens = -5 }.CacheMinPrefixTokens);
        }

        /// <summary>
        /// The keys of the section AIChat bind to the typed class.
        /// </summary>
        [Fact]
        public void Section_BindsFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AIChat:HistoryMessages"] = "8",
                ["AIChat:HistoryOlderMessageChars"] = "250",
                ["AIChat:HistoryMaxChars"] = "3000",
                ["AIChat:ConciseAnswers"] = "false",
                ["AIChat:ConciseWordLimit"] = "90",
                ["AIChat:MessagesPerUserPerDay"] = "0",
                ["AIChat:ModelCallsPerAccountPerDay"] = "750",
                ["AIChat:CacheMinPrefixTokens"] = "2048"
            }).Build();

            var setting = configuration.GetSection(AIChatSetting.SectionName).Get<AIChatSetting>()!;

            Assert.Equal((8, 250, 3000), (setting.HistoryMessages, setting.HistoryOlderMessageChars, setting.HistoryMaxChars));
            Assert.False(setting.ConciseAnswers);
            Assert.Equal((90, 0, 750, 2048), (setting.ConciseWordLimit, setting.MessagesPerUserPerDay, setting.ModelCallsPerAccountPerDay, setting.CacheMinPrefixTokens));
        }

        /// <summary>
        /// Since 2026-12-10 (owner instruction) no settings file of the API carries the chat tuning sections: the values are the code defaults, overridden by the AI Settings page. Only the
        /// three security pins may still be given by configuration (user secrets or the environment), so no file holds the section AIRetention or any other AIChat key.
        /// </summary>
        /// <param name="file">The settings file name.</param>
        [Theory]
        [InlineData("appsettings.json")]
        [InlineData("appsettings.Development.json")]
        [InlineData("appsettings.Pilot.json")]
        [InlineData("appsettings.Staging.json")]
        [InlineData("appsettings.Live.json")]
        public void EverySettingsFile_HasNoChatTuningSection(string file)
        {
            string? path = null;
            for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null && path is null; current = current.Parent)
            {
                string candidate = Path.Combine(current.FullName, "src", "Services", "AIAssistant", "CatholicConnect.AIAssistant.API", file);
                path = File.Exists(candidate) ? candidate : null;
            }

            Assert.NotNull(path);
            var configuration = new ConfigurationBuilder().AddJsonFile(path).Build();
            Assert.False(configuration.GetSection(AIChatSetting.SectionName).Exists());
            Assert.False(configuration.GetSection(AIRetentionSetting.SectionName).Exists());
        }

        /// <summary>
        /// The code defaults are the values the settings files used to carry, so removing the sections changed nothing.
        /// </summary>
        [Fact]
        public void Defaults_AreTheValuesTheSettingsFilesUsedToCarry()
        {
            var setting = new AIChatSetting();

            Assert.Equal((300, 4000, true, 120), (setting.HistoryOlderMessageChars, setting.HistoryMaxChars, setting.ConciseAnswers, setting.ConciseWordLimit));
            Assert.Equal((200, 2000, 1024, 6), (setting.MessagesPerUserPerDay, setting.ModelCallsPerAccountPerDay, setting.CacheMinPrefixTokens, setting.HistoryMessages));
            Assert.Equal((true, 0.85, 2, 200, 600, true), (setting.FaqEnabled, setting.FaqSimilarityThreshold, setting.FaqMinTokens, setting.FaqMaxCandidates, setting.FaqEstimatedTokensPerAnswer, setting.QuestionStatEnabled));
            Assert.False(new AIRetentionSetting().Enabled);
        }
    }
}
