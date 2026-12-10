namespace CatholicConnect.AIAssistant.API.Tests.Validators.AISetting
{
    /// <summary>
    /// Tests for the AI Settings validators: a code must be required, fit the column and be a setting of the catalog (the three security pins are refused as unknown); a value must be of the type and inside the
    /// range of its setting, with a message that names the setting; the list needs at least one item, at most the limit and each code once.
    /// </summary>
    public class AISettingValidatorTests
    {
        private static AISettingUpdateDTO Update(params (string Code, string Value)[] items)
        {
            return new AISettingUpdateDTO { Settings = [.. items.Select(item => new AISettingValueDTO { Code = item.Code, Value = item.Value })] };
        }

        /// <summary>
        /// A save of valid values of every type is valid, and so is a save that sends every setting of the catalog at its default.
        /// </summary>
        [Fact]
        public void Update_ValidValues_AreValid()
        {
            var validator = new AISettingUpdateDTOValidator();
            var everything = new AISettingUpdateDTO { Settings = [.. AISettingCatalog.All.Select(item => new AISettingValueDTO { Code = item.Code, Value = item.DefaultValue })] };

            Assert.True(validator.Validate(Update(("MaxOutputTokens", "2048"), ("FaqSimilarityThreshold", "0.9"), ("ConciseAnswers", "false"), ("AnthropicVersion", "2023-06-01"))).IsValid);
            Assert.True(validator.Validate(everything).IsValid);
        }

        /// <summary>
        /// A value of the wrong type or outside the range is refused with the sentence that names the setting and its limits.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="value">The value sent.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("MaxOutputTokens", "abc", "Maximum Answer Tokens must be a whole number.")]
        [InlineData("MaxOutputTokens", "0", "Maximum Answer Tokens must be between 1 and 64000.")]
        [InlineData("MaxOutputTokens", "64001", "Maximum Answer Tokens must be between 1 and 64000.")]
        [InlineData("MessagesPerUserPerDay", "-5", "Messages Per User Per Day must be between 0 and 1000000.")]
        [InlineData("FaqSimilarityThreshold", "abc", "FAQ Similarity Threshold must be a number, for example 0.85.")]
        [InlineData("FaqSimilarityThreshold", "1.5", "FAQ Similarity Threshold must be between 0.01 and 1.")]
        [InlineData("ConciseAnswers", "1", "Ask For Short Answers must be on or off.")]
        [InlineData("AnthropicVersion", "bad value", "Anthropic Version Header may hold letters, digits, dots, dashes and underscores only.")]
        [InlineData("AnthropicVersion", " ", "Anthropic Version Header must be between 1 and 40 characters.")]
        public void Update_BadValue_IsRefusedWithTheSettingNamed(string code, string value, string message)
        {
            var result = new AISettingUpdateDTOValidator().Validate(Update((code, value)));

            Assert.False(result.IsValid);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }

        /// <summary>
        /// An empty, too long or unknown code is refused, and each of the three security pins is an unknown code: it cannot be saved or reset through the page.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("", "Enter the setting code.")]
        [InlineData("   ", "Enter the setting code.")]
        [InlineData("AnthropicBaseUrl", "This setting is not known.")]
        [InlineData("AllowedProviderHosts", "This setting is not known.")]
        [InlineData("AllowedReplyHosts", "This setting is not known.")]
        [InlineData("NoSuchSetting", "This setting is not known.")]
        [InlineData("maxoutputtokens", "This setting is not known.")]
        public void Code_RequiredAndKnown(string code, string message)
        {
            var reset = new AISettingCodeDTOValidator().Validate(new AISettingCodeDTO { Code = code });
            var save = new AISettingUpdateDTOValidator().Validate(Update((code, "1")));

            Assert.False(reset.IsValid);
            Assert.Equal(message, reset.Errors[0].ErrorMessage);
            Assert.False(save.IsValid);
            Assert.Equal(message, save.Errors[0].ErrorMessage);
        }

        /// <summary>
        /// A code longer than the column is refused before the catalog is asked, and a value longer than the column is refused.
        /// </summary>
        [Fact]
        public void Lengths_AreHeldToTheColumns()
        {
            var longCode = new AISettingCodeDTOValidator().Validate(new AISettingCodeDTO { Code = new string('A', AISettingLimits.CodeMaxLength + 1) });
            var longValue = new AISettingUpdateDTOValidator().Validate(Update(("AnthropicVersion", new string('1', AISettingLimits.ValueMaxLength + 1))));

            Assert.Equal(AISettingMessages.CodeTooLong, longCode.Errors[0].ErrorMessage);
            Assert.Equal(AISettingMessages.ValueTooLong, longValue.Errors[0].ErrorMessage);
        }

        /// <summary>
        /// An empty list, a list over the limit and a code sent twice are refused with their messages.
        /// </summary>
        [Fact]
        public void List_NeedsItemsWithinTheLimitAndEachCodeOnce()
        {
            var validator = new AISettingUpdateDTOValidator();
            var tooMany = new AISettingUpdateDTO { Settings = [.. Enumerable.Range(0, AISettingLimits.MaxItems + 1).Select(_ => new AISettingValueDTO { Code = "HistoryMessages", Value = "6" })] };

            Assert.Equal(AISettingMessages.SettingsRequired, validator.Validate(Update()).Errors[0].ErrorMessage);
            Assert.Equal(AISettingMessages.SettingsRequired, validator.Validate(new AISettingUpdateDTO { Settings = null! }).Errors[0].ErrorMessage);
            Assert.Equal(AISettingMessages.TooManySettings, validator.Validate(tooMany).Errors[0].ErrorMessage);
            Assert.Equal(AISettingMessages.DuplicateCode, validator.Validate(Update(("HistoryMessages", "6"), ("HistoryMessages", "8"))).Errors[0].ErrorMessage);
        }

        /// <summary>
        /// The validators are registered in the assembly, so the filter runs them before the action: the types are found by the FluentValidation scan of the API assembly.
        /// </summary>
        [Fact]
        public void Validators_AreFoundInTheApiAssembly()
        {
            var types = typeof(AISettingController).Assembly.GetTypes().Where(type => type.BaseType is { IsGenericType: true } && type.BaseType.GetGenericTypeDefinition() == typeof(FluentValidation.AbstractValidator<>)).Select(type => type.Name).ToList();

            Assert.Contains(nameof(AISettingUpdateDTOValidator), types);
            Assert.Contains(nameof(AISettingCodeDTOValidator), types);
            Assert.Contains(nameof(AISettingValueDTOValidator), types);
        }
    }
}
