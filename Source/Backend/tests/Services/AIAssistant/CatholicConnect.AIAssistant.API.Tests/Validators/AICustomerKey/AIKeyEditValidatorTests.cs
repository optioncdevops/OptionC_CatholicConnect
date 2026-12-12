namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomerKey
{
    /// <summary>
    /// Tests for the label and key value rules of the whole-key edit (<see cref="AIKeyUpdateDTOValidator"/>, owner request 2026-12-10): the label is optional and at most 100 characters; the API key is optional
    /// (null or blank keeps the stored key) and, when given, 8 to 512 characters once trimmed with no whitespace or control character inside. Each refusal checks the catalog message, and no message repeats the key.
    /// </summary>
    public class AIKeyEditValidatorTests
    {
        private const string PlainKey = "sk-ant-api03-SECRET-abcd1234wxyz";

        private static string[] Messages(AIKeyUpdateDTO input)
        {
            return [.. new AIKeyUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// An edit with no label and no key value, with a label only, with a key value only, with both, and with a blank key value is valid.
        /// </summary>
        [Fact]
        public void Edit_LabelAndKeyOptional_AreValid()
        {
            AIKeyUpdateDTO[] inputs =
            [
                new() { Id = 7 },
                new() { Id = 7, Label = "Shared key" },
                new() { Id = 7, ApiKey = PlainKey },
                new() { Id = 7, Label = "Shared key", ApiKey = PlainKey },
                new() { Id = 7, ApiKey = "   " },
                new() { Id = 7, ApiKey = "" },
                new() { Id = 7, Label = "" }
            ];

            Assert.All(inputs, input => Assert.True(new AIKeyUpdateDTOValidator().Validate(input).IsValid));
        }

        /// <summary>
        /// A label of exactly 100 characters is valid (also padded with spaces) and one of 101 is refused with the label message.
        /// </summary>
        [Fact]
        public void Edit_Label_IsLimitedToItsColumn()
        {
            var longest = new AIKeyUpdateDTO { Id = 7, Label = " " + new string('a', AICustomerApiKeyLimits.LabelMaxLength) + " " };
            var tooLong = new AIKeyUpdateDTO { Id = 7, Label = new string('a', AICustomerApiKeyLimits.LabelMaxLength + 1) };

            Assert.True(new AIKeyUpdateDTOValidator().Validate(longest).IsValid);
            Assert.Contains(AICustomerKeyMessages.LabelTooLong, Messages(tooLong));
        }

        /// <summary>
        /// A key value of 8 characters and one of 512 characters are valid (the widest bound of the two add paths); 7 is too short and 513 too long.
        /// </summary>
        [Fact]
        public void Edit_ApiKey_Is8To512Characters()
        {
            var shortest = new AIKeyUpdateDTO { Id = 7, ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMinLength) };
            var longest = new AIKeyUpdateDTO { Id = 7, ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMaxLength) };
            var tooShort = new AIKeyUpdateDTO { Id = 7, ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMinLength - 1) };
            var tooLong = new AIKeyUpdateDTO { Id = 7, ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMaxLength + 1) };

            Assert.True(new AIKeyUpdateDTOValidator().Validate(shortest).IsValid);
            Assert.True(new AIKeyUpdateDTOValidator().Validate(longest).IsValid);
            Assert.Contains(AICustomerKeyMessages.ApiKeyTooShort, Messages(tooShort));
            Assert.Contains(AICustomerKeyMessages.ApiKeyTooLong, Messages(tooLong));
        }

        /// <summary>
        /// A key value with a space, a tab, a line break or a control character inside is refused, and the message does not repeat the key.
        /// </summary>
        /// <param name="apiKey">The key value of the request.</param>
        [Theory]
        [InlineData("sk-ant-0123 456789")]
        [InlineData("sk-ant-0123\t456789")]
        [InlineData("sk-ant-0123\n456789")]
        [InlineData("sk-ant-0123\u0007456789")]
        public void Edit_ApiKeyWithWhitespaceOrControlCharacter_IsRefusedWithoutRepeatingTheKey(string apiKey)
        {
            string[] messages = Messages(new AIKeyUpdateDTO { Id = 7, ApiKey = apiKey });

            Assert.Contains(AICustomerKeyMessages.ApiKeyInvalidCharacters, messages);
            Assert.DoesNotContain(messages, message => message.Contains("sk-ant", StringComparison.Ordinal));
        }

        /// <summary>
        /// A key value is trimmed before it is judged: leading and trailing white space is allowed, so a pasted key with a trailing newline is valid.
        /// </summary>
        [Fact]
        public void Edit_ApiKeyWithSurroundingWhitespace_IsValid()
        {
            Assert.True(new AIKeyUpdateDTOValidator().Validate(new AIKeyUpdateDTO { Id = 7, ApiKey = "  " + PlainKey + "\n" }).IsValid);
        }

        /// <summary>
        /// The edit input carries the key value only inward: it is a property of the request DTO, never of the DTO the repository gets.
        /// </summary>
        [Fact]
        public void ApiKey_IsOnlyOnTheRequestDto()
        {
            Assert.NotNull(typeof(AIKeyUpdateDTO).GetProperty(nameof(AIKeyUpdateDTO.ApiKey)));
            Assert.Null(typeof(AIKeyUpdateStoreDTO).GetProperty(nameof(AIKeyUpdateDTO.ApiKey)));
        }
    }
}
