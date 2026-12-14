namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomerKey
{
    /// <summary>
    /// Tests for <see cref="AIPlatformKeyDTOValidator"/>: a positive provider, a label that is required and at most 100 characters, and a key of 8 to 512 characters once trimmed with no whitespace or control character.
    /// Each refusal checks the exact catalog text, and no message repeats the key.
    /// </summary>
    public class AIPlatformKeyValidatorTests
    {
        private const string PlainKey = "AIzaSy-SECRET-platform-key-0123456789";

        private static AIPlatformKeyDTO Valid()
        {
            return new AIPlatformKeyDTO { ProviderId = 3, Label = "OptionC Gemini", ApiKey = PlainKey };
        }

        /// <summary>
        /// A provider, a label and a key are valid; a key with outer white space is valid because the service trims it; the longest key (512) and the shortest (8) are valid.
        /// </summary>
        [Fact]
        public void Add_ValidInput_IsValid()
        {
            var input = Valid();
            Assert.True(new AIPlatformKeyDTOValidator().Validate(input).IsValid);
            input.ApiKey = "  " + PlainKey + "\n";
            Assert.True(new AIPlatformKeyDTOValidator().Validate(input).IsValid);
            input.ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMaxLength);
            Assert.True(new AIPlatformKeyDTOValidator().Validate(input).IsValid);
            input.ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMinLength);
            Assert.True(new AIPlatformKeyDTOValidator().Validate(input).IsValid);
        }

        /// <summary>
        /// A provider that is not positive, an empty or too long label, and a key that is empty, too short, too long or holds white space or a control character are refused with their texts; no text holds the key.
        /// </summary>
        [Fact]
        public void Add_BadInput_IsRefusedWithoutRepeatingTheKey()
        {
            var noProvider = Valid();
            noProvider.ProviderId = 0;
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(noProvider).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ProviderRequired);

            var noLabel = Valid();
            noLabel.Label = "   ";
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(noLabel).Errors, error => error.ErrorMessage == AICustomerKeyMessages.PlatformKeyLabelRequired);

            var longLabel = Valid();
            longLabel.Label = new string('l', AIPlatformKeyLimits.LabelMaxLength + 1);
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(longLabel).Errors, error => error.ErrorMessage == AICustomerKeyMessages.LabelTooLong);

            var empty = Valid();
            empty.ApiKey = "";
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(empty).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyRequired);

            var shortKey = Valid();
            shortKey.ApiKey = "abcdefg";
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(shortKey).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyTooShort);

            var longKey = Valid();
            longKey.ApiKey = new string('k', AIPlatformKeyLimits.ApiKeyMaxLength + 1);
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(longKey).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyTooLong);

            var inner = Valid();
            inner.ApiKey = "AIzaSy-SECRET key-with-space";
            var innerResult = new AIPlatformKeyDTOValidator().Validate(inner);
            Assert.Contains(innerResult.Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyInvalidCharacters);
            Assert.DoesNotContain(innerResult.Errors, error => error.ErrorMessage.Contains("SECRET", StringComparison.Ordinal) || error.ErrorMessage.Contains("AIza", StringComparison.Ordinal));

            var control = Valid();
            control.ApiKey = "AIzaSy-SECRET\u0001-key";
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(control).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyInvalidCharacters);
        }
    }
}