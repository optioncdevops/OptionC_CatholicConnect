namespace CatholicConnect.AIAssistant.Application.Tests.Services.AISetting
{
    /// <summary>
    /// Tests for <see cref="AISettingCatalog"/>: the catalog describes every tunable property of the two settings classes (and none of the three security pins), its defaults equal the classes' defaults, every
    /// value of its range passes through the property setters unchanged, a value is checked strictly by type and range, and the texts follow the label and message rules.
    /// </summary>
    public class AISettingCatalogTests
    {
        private static readonly string[] _pins = [nameof(AIChatSetting.AllowedProviderHosts), nameof(AIChatSetting.AllowedReplyHosts), nameof(AIChatSetting.AnthropicBaseUrl)];

        /// <summary>
        /// The catalog holds every settable property of AIChatSetting and AIRetentionSetting except the three security pins, so a property added to a class later fails this test until it is catalogued or
        /// deliberately pinned.
        /// </summary>
        [Fact]
        public void Catalog_HoldsEveryTunablePropertyAndNoSecurityPin()
        {
            string[] chat = [.. typeof(AIChatSetting).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.SetMethod is not null).Select(property => property.Name)];
            string[] retention = [.. typeof(AIRetentionSetting).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.SetMethod is not null).Select(property => property.Name)];

            Assert.Equal([.. chat.Except(_pins).Order()], [.. AISettingCatalog.All.Where(item => item.Target == AISettingTargets.Chat).Select(item => item.Code).Order()]);
            Assert.Equal([.. retention.Order()], [.. AISettingCatalog.All.Where(item => item.Target == AISettingTargets.Retention).Select(item => item.Code).Order()]);
            Assert.All(_pins, pin => Assert.Null(AISettingCatalog.Find(pin)));
            Assert.Equal(AISettingCatalog.All.Count, AISettingCatalog.All.Select(item => item.Code).Distinct().Count());
        }

        /// <summary>
        /// The default of every entry equals what a new settings instance holds, so the "Default" the page shows is the truth of the class.
        /// </summary>
        [Fact]
        public void Defaults_EqualTheDefaultsOfTheSettingsClasses()
        {
            var chat = new AIChatSetting();
            var retention = new AIRetentionSetting();

            Assert.All(AISettingCatalog.All, item => Assert.Equal(item.DefaultValue, AISettingCatalog.Read(chat, retention, item)));
        }

        /// <summary>
        /// Every default is itself a valid value, and the lowest and the highest allowed value pass through the property setter unchanged: the catalog range never asks for a value the class would clamp.
        /// </summary>
        [Fact]
        public void EveryValueOfTheRange_PassesTheSettersUnchanged()
        {
            foreach (var item in AISettingCatalog.All)
            {
                Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(item.Code, item.DefaultValue, out _));
                if (item.Type is AISettingTypes.Int or AISettingTypes.Decimal)
                {
                    foreach (decimal limit in new[] { item.Min!.Value, item.Max!.Value })
                    {
                        string text = limit.ToString(CultureInfo.InvariantCulture);
                        Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(item.Code, text, out string canonical));
                        var chat = new AIChatSetting();
                        var retention = new AIRetentionSetting();
                        AISettingCatalog.Apply(chat, retention, item, canonical);
                        Assert.Equal(canonical, AISettingCatalog.Read(chat, retention, item));
                    }
                }
            }
        }

        /// <summary>
        /// The two flags that gate a one-time start (the retention job) and the three rate limit settings are the only ones a restart is needed for; every other setting is live. The catalog is honest about it.
        /// </summary>
        [Fact]
        public void AppliesLive_IsFalseOnlyForTheSettingsReadOnceAtStart()
        {
            string[] restart = [nameof(AIChatSetting.MaxConcurrentSendsPerUser), nameof(AIChatSetting.SendsPerMinutePerUser), nameof(AIChatSetting.ConversationStartsPerMinutePerUser), nameof(AIRetentionSetting.Enabled), nameof(AIRetentionSetting.RunHourUtc)];

            Assert.Equal([.. restart.Order()], [.. AISettingCatalog.All.Where(item => !item.AppliesLive).Select(item => item.Code).Order()]);
        }

        /// <summary>
        /// Labels are Title Case, descriptions are sentence case ending with a period, every group is a known group and every numeric range is ordered.
        /// </summary>
        [Fact]
        public void Texts_FollowTheLabelAndDescriptionRules()
        {
            var groups = typeof(AISettingGroups).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!).ToList();

            foreach (var item in AISettingCatalog.All)
            {
                Assert.All(item.Label.Split(' '), word => Assert.True(char.IsUpper(word[0]) || char.IsDigit(word[0]) || word[0] == '(', $"{item.Code}: '{word}' in the label is not Title Case."));
                Assert.True(char.IsUpper(item.Description[0]) && item.Description.EndsWith('.'), $"{item.Code}: the description is not a sentence.");
                Assert.Contains(item.Group, groups);
                Assert.Contains(item.Type, new[] { AISettingTypes.Int, AISettingTypes.Decimal, AISettingTypes.Bool, AISettingTypes.Text });
                Assert.True(item.Type == AISettingTypes.Bool ? item.Min is null && item.Max is null : item.Min <= item.Max, $"{item.Code}: the range is wrong.");
            }
        }

        /// <summary>
        /// The catalog keeps the settings of a group together, so the page can draw one card per group in order.
        /// </summary>
        [Fact]
        public void Groups_AreContiguousInTheOrderOfTheGroupList()
        {
            var order = AISettingCatalog.All.Select(item => item.Group).Distinct().ToList();

            Assert.Equal(AISettingCatalog.All.Select(item => item.Group).Distinct().Count(), order.Count);
            Assert.Equal([AISettingGroups.Answers, AISettingGroups.History, AISettingGroups.Limits, AISettingGroups.RateLimits, AISettingGroups.ProviderCalls, AISettingGroups.Cache, AISettingGroups.Faq, AISettingGroups.DataAnswers, AISettingGroups.Actions, AISettingGroups.Retention], order);
            Assert.Equal(order.Count, AISettingCatalog.All.Where((item, index) => index == 0 || item.Group != AISettingCatalog.All[index - 1].Group).Count());
        }

        /// <summary>
        /// A whole number, a decimal, a flag and a text are accepted when they fit, and stored in their canonical form.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="value">The value sent.</param>
        /// <param name="expected">The canonical value.</param>
        [Theory]
        [InlineData("MaxOutputTokens", "2048", "2048")]
        [InlineData("MaxOutputTokens", "  2048  ", "2048")]
        [InlineData("MaxOutputTokens", "+64000", "64000")]
        [InlineData("MessagesPerUserPerDay", "0", "0")]
        [InlineData("FaqSimilarityThreshold", "0.90", "0.9")]
        [InlineData("FaqSimilarityThreshold", "1", "1")]
        [InlineData("ConciseAnswers", "False", "false")]
        [InlineData("ConciseAnswers", " TRUE ", "true")]
        [InlineData("AnthropicVersion", " 2023-06-01 ", "2023-06-01")]
        [InlineData("Enabled", "true", "true")]
        public void Check_ValidValue_IsAcceptedInCanonicalForm(string code, string value, string expected)
        {
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(code, value, out string canonical));
            Assert.Equal(expected, canonical);
        }

        /// <summary>
        /// A value of the wrong type is an invalid value, a value outside the range is out of range, and an unknown code (including each security pin) is unknown; nothing is guessed.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="value">The value sent.</param>
        /// <param name="expected">The expected outcome.</param>
        [Theory]
        [InlineData("MaxOutputTokens", "abc", AISettingCheckOutcome.InvalidValue)]
        [InlineData("MaxOutputTokens", "10.5", AISettingCheckOutcome.InvalidValue)]
        [InlineData("MaxOutputTokens", "1e3", AISettingCheckOutcome.InvalidValue)]
        [InlineData("MaxOutputTokens", "", AISettingCheckOutcome.InvalidValue)]
        [InlineData("MaxOutputTokens", null, AISettingCheckOutcome.InvalidValue)]
        [InlineData("MaxOutputTokens", "0", AISettingCheckOutcome.OutOfRange)]
        [InlineData("MaxOutputTokens", "64001", AISettingCheckOutcome.OutOfRange)]
        [InlineData("MessagesPerUserPerDay", "-1", AISettingCheckOutcome.OutOfRange)]
        [InlineData("RunHourUtc", "24", AISettingCheckOutcome.OutOfRange)]
        [InlineData("FaqSimilarityThreshold", "0", AISettingCheckOutcome.OutOfRange)]
        [InlineData("FaqSimilarityThreshold", "1.01", AISettingCheckOutcome.OutOfRange)]
        [InlineData("FaqSimilarityThreshold", "0,85", AISettingCheckOutcome.InvalidValue)]
        [InlineData("ConciseAnswers", "1", AISettingCheckOutcome.InvalidValue)]
        [InlineData("ConciseAnswers", "yes", AISettingCheckOutcome.InvalidValue)]
        [InlineData("AnthropicVersion", "2023 06 01", AISettingCheckOutcome.InvalidValue)]
        [InlineData("AnthropicVersion", "v1\r\nX-Evil: 1", AISettingCheckOutcome.InvalidValue)]
        [InlineData("AnthropicVersion", "   ", AISettingCheckOutcome.OutOfRange)]
        [InlineData("AnthropicVersion", "2023-06-01-2023-06-01-2023-06-01-2023-06-01", AISettingCheckOutcome.OutOfRange)]
        [InlineData("AllowedProviderHosts", "x", AISettingCheckOutcome.UnknownCode)]
        [InlineData("AllowedReplyHosts", "x", AISettingCheckOutcome.UnknownCode)]
        [InlineData("AnthropicBaseUrl", "https://example.com", AISettingCheckOutcome.UnknownCode)]
        [InlineData("NoSuchSetting", "1", AISettingCheckOutcome.UnknownCode)]
        [InlineData("maxoutputtokens", "1", AISettingCheckOutcome.UnknownCode)]
        [InlineData("", "1", AISettingCheckOutcome.UnknownCode)]
        [InlineData(null, "1", AISettingCheckOutcome.UnknownCode)]
        public void Check_BadValueOrCode_IsRefused(string? code, string? value, AISettingCheckOutcome expected)
        {
            Assert.Equal(expected, AISettingCatalog.Check(code, value, out string canonical));
            Assert.Equal(string.Empty, canonical);
        }

        /// <summary>
        /// Describe names the setting and its limits, in sentence case, for each refusal; a valid value has no message.
        /// </summary>
        [Fact]
        public void Describe_NamesTheSettingAndItsLimits()
        {
            Assert.Equal("Maximum Answer Tokens must be between 1 and 64000.", AISettingCatalog.Describe("MaxOutputTokens", AISettingCheckOutcome.OutOfRange));
            Assert.Equal("Maximum Answer Tokens must be a whole number.", AISettingCatalog.Describe("MaxOutputTokens", AISettingCheckOutcome.InvalidValue));
            Assert.Equal("FAQ Similarity Threshold must be a number, for example 0.85.", AISettingCatalog.Describe("FaqSimilarityThreshold", AISettingCheckOutcome.InvalidValue));
            Assert.Equal("Ask For Short Answers must be on or off.", AISettingCatalog.Describe("ConciseAnswers", AISettingCheckOutcome.InvalidValue));
            Assert.Equal("Anthropic Version Header must be between 1 and 40 characters.", AISettingCatalog.Describe("AnthropicVersion", AISettingCheckOutcome.OutOfRange));
            Assert.Equal("Anthropic Version Header may hold letters, digits, dots, dashes and underscores only.", AISettingCatalog.Describe("AnthropicVersion", AISettingCheckOutcome.InvalidValue));
            Assert.Equal(AISettingMessages.UnknownCode, AISettingCatalog.Describe("AnthropicBaseUrl", AISettingCheckOutcome.UnknownCode));
            Assert.Equal(AISettingMessages.UnknownCode, AISettingCatalog.Describe("Nope", AISettingCheckOutcome.InvalidValue));
            Assert.Equal(string.Empty, AISettingCatalog.Describe("MaxOutputTokens", AISettingCheckOutcome.Valid));
            Assert.Equal(string.Empty, AISettingCatalog.Describe(null, AISettingCheckOutcome.Valid));
        }

        /// <summary>
        /// Apply goes through the property setter, so a value that the class would normalise is still normalised by the class (the class stays the single place of the clamps): a retention batch the
        /// procedure would clamp is not changed here, and the pins are untouched.
        /// </summary>
        [Fact]
        public void Apply_ChangesOnlyTheNamedProperty()
        {
            var chat = new AIChatSetting();
            var retention = new AIRetentionSetting();

            AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[nameof(AIChatSetting.MaxOutputTokens)], "4096");
            AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[nameof(AIChatSetting.FaqSimilarityThreshold)], "0.9");
            AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[nameof(AIChatSetting.ConciseAnswers)], "false");
            AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[nameof(AIChatSetting.AnthropicVersion)], "2024-01-01");
            AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[nameof(AIRetentionSetting.Enabled)], "true");
            AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[nameof(AIRetentionSetting.RunHourUtc)], "5");

            Assert.Equal(4096, chat.MaxOutputTokens);
            Assert.Equal(0.9, chat.FaqSimilarityThreshold);
            Assert.False(chat.ConciseAnswers);
            Assert.Equal("2024-01-01", chat.AnthropicVersion);
            Assert.True(retention.Enabled);
            Assert.Equal(5, retention.RunHourUtc);
            Assert.Equal(6, chat.HistoryMessages);
            Assert.Equal("https://api.anthropic.com", chat.AnthropicBaseUrl);
            Assert.Empty(chat.AllowedReplyHosts);
        }
    }
}
