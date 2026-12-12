namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomerKey
{
    /// <summary>
    /// Tests for <see cref="AICustomerApiKeyDTOValidator"/>: the key is required, 8 to 500 characters once trimmed, with no whitespace or control character inside; the account and provider are
    /// positive; the label fits its column. Each refusal checks the exact catalog text, and no message repeats the key.
    /// </summary>
    public class AICustomerApiKeyValidatorTests
    {
        private const string PlainKey = "sk-ant-api03-SECRET-abcd1234wxyz";

        private static AICustomerApiKeyDTO Valid(string key = PlainKey)
        {
            return new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = key };
        }

        /// <summary>
        /// A key with an account and a provider is valid; the label is optional.
        /// </summary>
        [Fact]
        public void Save_ValidKeyWithoutLabel_IsValid()
        {
            Assert.True(new AICustomerApiKeyDTOValidator().Validate(Valid()).IsValid);
        }

        /// <summary>
        /// A key with outer spaces is valid because the service trims it.
        /// </summary>
        [Fact]
        public void Save_KeyWithOuterWhitespace_IsValid()
        {
            Assert.True(new AICustomerApiKeyDTOValidator().Validate(Valid("  " + PlainKey + "\n")).IsValid);
        }

        /// <summary>
        /// An empty, blank or missing key is refused as required.
        /// </summary>
        /// <param name="key">The key text.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Save_EmptyKey_IsRefused(string? key)
        {
            var result = new AICustomerApiKeyDTOValidator().Validate(Valid(key!));

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyRequired);
        }

        /// <summary>
        /// A key shorter than 8 characters is refused.
        /// </summary>
        [Fact]
        public void Save_TooShortKey_IsRefused()
        {
            var result = new AICustomerApiKeyDTOValidator().Validate(Valid("abcdefg"));

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyTooShort);
        }

        /// <summary>
        /// A key of 500 characters is valid and one of 501 is refused.
        /// </summary>
        [Fact]
        public void Save_KeyLength_IsLimitedTo500()
        {
            Assert.True(new AICustomerApiKeyDTOValidator().Validate(Valid(new string('k', 500))).IsValid);
            var result = new AICustomerApiKeyDTOValidator().Validate(Valid(new string('k', 501)));

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerKeyMessages.ApiKeyTooLong);
        }

        /// <summary>
        /// A key with a space, a tab, a line break or another control character inside is refused, and the message does not repeat the key.
        /// </summary>
        /// <param name="key">The key text.</param>
        [Theory]
        [InlineData("sk-ant-api03 SECRET-abcd")]
        [InlineData("sk-ant-api03\tSECRET-abcd")]
        [InlineData("sk-ant-api03\nSECRET-abcd")]
        [InlineData("sk-ant-api03\u0000SECRET-abcd")]
        [InlineData("sk-ant-api03\u007fSECRET-abcd")]
        public void Save_KeyWithWhitespaceOrControlCharacters_IsRefusedWithoutEchoingTheKey(string key)
        {
            var result = new AICustomerApiKeyDTOValidator().Validate(Valid(key));

            var error = Assert.Single(result.Errors);
            Assert.Equal(AICustomerKeyMessages.ApiKeyInvalidCharacters, error.ErrorMessage);
            Assert.DoesNotContain("SECRET", error.ErrorMessage, StringComparison.Ordinal);
        }

        /// <summary>
        /// An account or provider that is not positive is refused.
        /// </summary>
        [Fact]
        public void Save_NoAccountOrProvider_IsRefused()
        {
            var result = new AICustomerApiKeyDTOValidator().Validate(new AICustomerApiKeyDTO { ApiKey = PlainKey });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
            var provider = new AICustomerApiKeyDTOValidator().Validate(new AICustomerApiKeyDTO { AccountId = 5, ApiKey = PlainKey });
            Assert.Contains(provider.Errors, error => error.ErrorMessage == AICustomerKeyMessages.ProviderRequired);
        }

        /// <summary>
        /// A label of 100 characters is valid and one of 101 is refused.
        /// </summary>
        [Fact]
        public void Save_LabelLength_IsLimitedTo100()
        {
            var ok = Valid();
            ok.Label = new string('l', 100);
            var tooLong = Valid();
            tooLong.Label = new string('l', 101);

            Assert.True(new AICustomerApiKeyDTOValidator().Validate(ok).IsValid);
            Assert.Contains(new AICustomerApiKeyDTOValidator().Validate(tooLong).Errors, error => error.ErrorMessage == AICustomerKeyMessages.LabelTooLong);
        }
    }
}
