namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIProvider
{
    /// <summary>
    /// Tests for the provider, model and token weight validators, with the SSRF table of the provider base URL: what the validator (which knows no provider kind) refuses for every kind, with the
    /// exact message. The kind rule (https and a public address for a public provider) is applied by AIProviderService and tested there.
    /// </summary>
    public class AIProviderValidatorTests
    {
        private static AIProviderUpdateDTO Provider(string? baseUrl)
        {
            return new AIProviderUpdateDTO { Id = 1, Name = "Anthropic", BaseUrl = baseUrl, IsActive = true };
        }

        private static AIModelDTO Model()
        {
            return new AIModelDTO { ProviderId = 1, ModelCode = "model-x-1.5", DisplayName = "Model X", ContextWindow = 200_000, MaxOutputTokens = 8_000 };
        }

        /// <summary>
        /// Addresses the validator lets through: no URL (the provider's own endpoint), a public https URL, and the local addresses that only the service may refuse by kind.
        /// </summary>
        /// <param name="baseUrl">The base URL.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("https://api.anthropic.com")]
        [InlineData("https://api.openai.com/v1")]
        [InlineData("  https://api.example.com  ")]
        [InlineData("http://localhost:11434")]
        [InlineData("http://192.168.1.50:8000/v1")]
        [InlineData("https://10.0.0.5")]
        public void Provider_AcceptableUrls_AreValid(string? baseUrl)
        {
            Assert.True(new AIProviderUpdateDTOValidator().Validate(Provider(baseUrl)).IsValid);
        }

        /// <summary>
        /// The SSRF table: every shape and address the validator refuses for any provider kind, with the message the page shows.
        /// </summary>
        /// <param name="baseUrl">The base URL.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("not a url", AIProviderMessages.BaseUrlNotAbsolute)]
        [InlineData("api.example.com", AIProviderMessages.BaseUrlNotAbsolute)]
        [InlineData("/relative/path", AIProviderMessages.BaseUrlNotAbsolute)]
        [InlineData("ftp://api.example.com", AIProviderMessages.BaseUrlUnsupportedScheme)]
        [InlineData("file:///etc/passwd", AIProviderMessages.BaseUrlUnsupportedScheme)]
        [InlineData("gopher://api.example.com", AIProviderMessages.BaseUrlUnsupportedScheme)]
        [InlineData("javascript:alert(1)", AIProviderMessages.BaseUrlUnsupportedScheme)]
        [InlineData("https://user:pass@api.example.com", AIProviderMessages.BaseUrlHasCredentials)]
        [InlineData("https://user@api.example.com", AIProviderMessages.BaseUrlHasCredentials)]
        [InlineData("https://api.example.com/v1?key=abc", AIProviderMessages.BaseUrlHasQueryOrFragment)]
        [InlineData("https://api.example.com/v1#frag", AIProviderMessages.BaseUrlHasQueryOrFragment)]
        [InlineData("https://169.254.169.254", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("http://169.254.169.254/latest/meta-data", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("https://169.254.1.1", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("https://0.0.0.0", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("https://[fe80::1]", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("https://[::]", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("https://metadata.google.internal", AIProviderMessages.BaseUrlForbidden)]
        public void Provider_UnsafeUrls_AreRefusedWithTheMatchingMessage(string baseUrl, string message)
        {
            var result = new AIProviderUpdateDTOValidator().Validate(Provider(baseUrl));

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        /// <summary>
        /// A base URL longer than the column is refused with the length message only.
        /// </summary>
        [Fact]
        public void Provider_UrlLongerThanTheColumn_IsRefused()
        {
            string url = "https://api.example.com/" + new string('a', AIProviderLimits.BaseUrlMaxLength);

            var result = new AIProviderUpdateDTOValidator().Validate(Provider(url));

            Assert.Equal([AIProviderMessages.BaseUrlTooLong], result.Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>
        /// The provider needs an id and a name that fits its column.
        /// </summary>
        [Fact]
        public void Provider_IdAndName_AreChecked()
        {
            var noId = Provider(null);
            noId.Id = 0;
            var blank = Provider(null);
            blank.Name = "   ";
            var tooLong = Provider(null);
            tooLong.Name = new string('n', AIProviderLimits.ProviderNameMaxLength + 1);

            Assert.Contains(new AIProviderUpdateDTOValidator().Validate(noId).Errors, error => error.ErrorMessage == AIProviderMessages.IdRequired);
            Assert.Contains(new AIProviderUpdateDTOValidator().Validate(blank).Errors, error => error.ErrorMessage == AIProviderMessages.NameRequired);
            Assert.Contains(new AIProviderUpdateDTOValidator().Validate(tooLong).Errors, error => error.ErrorMessage == AIProviderMessages.NameTooLong);
        }

        /// <summary>
        /// A model with a normal code, name and limits is valid; the limits are optional.
        /// </summary>
        [Fact]
        public void Model_Valid_IsValid()
        {
            var noLimits = Model();
            noLimits.ContextWindow = null;
            noLimits.MaxOutputTokens = null;

            Assert.True(new AIModelDTOValidator().Validate(Model()).IsValid);
            Assert.True(new AIModelDTOValidator().Validate(noLimits).IsValid);
        }

        /// <summary>
        /// A model code with a space, a quote, a semicolon or another character a code never has is refused, and so is an empty or an over-long one.
        /// </summary>
        /// <param name="code">The model code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("", AIProviderMessages.ModelCodeRequired)]
        [InlineData("   ", AIProviderMessages.ModelCodeRequired)]
        [InlineData("model x", AIProviderMessages.ModelCodeInvalid)]
        [InlineData("model;drop", AIProviderMessages.ModelCodeInvalid)]
        [InlineData("model'x", AIProviderMessages.ModelCodeInvalid)]
        [InlineData("-model", AIProviderMessages.ModelCodeInvalid)]
        [InlineData("<script>", AIProviderMessages.ModelCodeInvalid)]
        public void Model_BadCode_IsRefused(string code, string message)
        {
            var input = Model();
            input.ModelCode = code;

            Assert.Contains(new AIModelDTOValidator().Validate(input).Errors, error => error.ErrorMessage == message);
        }

        /// <summary>
        /// The model code of exactly the column width is valid and one more is refused; the usual code shapes of every provider are valid.
        /// </summary>
        /// <param name="code">A valid model code.</param>
        [Theory]
        [InlineData("claude-sonnet-4-5")]
        [InlineData("gpt-4.1-mini")]
        [InlineData("gemini-2.5-flash")]
        [InlineData("llama3:8b")]
        [InlineData("org/model_name-v2")]
        public void Model_UsualCodes_AreValid(string code)
        {
            var input = Model();
            input.ModelCode = code;

            Assert.True(new AIModelDTOValidator().Validate(input).IsValid);
        }

        /// <summary>
        /// A code longer than the column is refused.
        /// </summary>
        [Fact]
        public void Model_CodeLongerThanTheColumn_IsRefused()
        {
            var input = Model();
            input.ModelCode = new string('m', AIProviderLimits.ModelCodeMaxLength + 1);

            Assert.Contains(new AIModelDTOValidator().Validate(input).Errors, error => error.ErrorMessage == AIProviderMessages.ModelCodeTooLong);
        }

        /// <summary>
        /// The display name is required and fits its column; the limits are within 1 to 10 million and the output limit is not above the context window.
        /// </summary>
        [Fact]
        public void Model_NameAndLimits_AreChecked()
        {
            var blank = Model();
            blank.DisplayName = " ";
            var zero = Model();
            zero.ContextWindow = 0;
            var huge = Model();
            huge.MaxOutputTokens = AIProviderLimits.TokenLimitMax + 1;
            var above = Model();
            above.MaxOutputTokens = 300_000;

            Assert.Contains(new AIModelDTOValidator().Validate(blank).Errors, error => error.ErrorMessage == AIProviderMessages.ModelNameRequired);
            Assert.Contains(new AIModelDTOValidator().Validate(zero).Errors, error => error.ErrorMessage == AIProviderMessages.TokenLimitOutOfRange);
            Assert.Contains(new AIModelDTOValidator().Validate(huge).Errors, error => error.ErrorMessage == AIProviderMessages.TokenLimitOutOfRange);
            Assert.Contains(new AIModelDTOValidator().Validate(above).Errors, error => error.ErrorMessage == AIProviderMessages.MaxOutputExceedsContext);
        }

        /// <summary>
        /// A model update needs a positive id and the same rules as an add (the code is not part of it).
        /// </summary>
        [Fact]
        public void ModelUpdate_NeedsAnIdAndTheSharedRules()
        {
            var valid = new AIModelUpdateDTO { Id = 4, DisplayName = "Model X", ContextWindow = 1000, MaxOutputTokens = 500 };
            var noId = new AIModelUpdateDTO { Id = 0, DisplayName = "Model X" };
            var badName = new AIModelUpdateDTO { Id = 4, DisplayName = "" };

            Assert.True(new AIModelUpdateDTOValidator().Validate(valid).IsValid);
            Assert.Contains(new AIModelUpdateDTOValidator().Validate(noId).Errors, error => error.ErrorMessage == AIProviderMessages.ModelIdRequired);
            Assert.Contains(new AIModelUpdateDTOValidator().Validate(badName).Errors, error => error.ErrorMessage == AIProviderMessages.ModelNameRequired);
        }

        /// <summary>
        /// A provider filter, when given, is positive.
        /// </summary>
        [Fact]
        public void Queries_IdsArePositive()
        {
            Assert.True(new AIModelQueryDTOValidator().Validate(new AIModelQueryDTO()).IsValid);
            Assert.Contains(new AIModelQueryDTOValidator().Validate(new AIModelQueryDTO { ProviderId = 0 }).Errors, error => error.ErrorMessage == AIProviderMessages.IdRequired);
        }

        /// <summary>
        /// Weights from 0 to 10 with up to four decimals are valid, for the default row and for a model.
        /// </summary>
        [Fact]
        public void Weight_InRange_IsValid()
        {
            var zero = new AITokenWeightDTO();
            var top = new AITokenWeightDTO { ModelId = 4, InputWeight = 10m, OutputWeight = 5m, CacheWriteWeight = 1.25m, CacheReadWeight = 0.1m };
            var precise = new AITokenWeightDTO { InputWeight = 1.2345m, OutputWeight = 5m, CacheWriteWeight = 1m, CacheReadWeight = 0.1m };

            Assert.True(new AITokenWeightDTOValidator().Validate(zero).IsValid);
            Assert.True(new AITokenWeightDTOValidator().Validate(top).IsValid);
            Assert.True(new AITokenWeightDTOValidator().Validate(precise).IsValid);
        }

        /// <summary>
        /// A weight below 0 or above 10 is refused for each of the four weights, and one with more than four decimals too.
        /// </summary>
        /// <param name="field">Which weight: 0 input, 1 output, 2 cache write, 3 cache read.</param>
        /// <param name="value">The weight.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(0, "-0.0001", AIProviderMessages.WeightOutOfRange)]
        [InlineData(1, "10.0001", AIProviderMessages.WeightOutOfRange)]
        [InlineData(2, "11", AIProviderMessages.WeightOutOfRange)]
        [InlineData(3, "-1", AIProviderMessages.WeightOutOfRange)]
        [InlineData(0, "1.12345", AIProviderMessages.WeightTooPrecise)]
        public void Weight_OutOfRangeOrTooPrecise_IsRefused(int field, string value, string message)
        {
            var input = new AITokenWeightDTO { InputWeight = 1m, OutputWeight = 1m, CacheWriteWeight = 1m, CacheReadWeight = 1m };
            decimal weight = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
            switch (field)
            {
                case 0: input.InputWeight = weight; break;
                case 1: input.OutputWeight = weight; break;
                case 2: input.CacheWriteWeight = weight; break;
                default: input.CacheReadWeight = weight; break;
            }

            Assert.Contains(new AITokenWeightDTOValidator().Validate(input).Errors, error => error.ErrorMessage == message);
        }

        /// <summary>
        /// A model id on a weight row, when given, must be positive.
        /// </summary>
        [Fact]
        public void Weight_ModelIdMustBePositiveWhenGiven()
        {
            var result = new AITokenWeightDTOValidator().Validate(new AITokenWeightDTO { ModelId = 0, InputWeight = 1, OutputWeight = 1, CacheWriteWeight = 1, CacheReadWeight = 1 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AIProviderMessages.WeightModelInvalid);
        }
        /// <summary>
        /// The size of a model is optional and 1 to 3: none, 1, 2 and 3 are valid for add and update; 0 and 4 are refused with the catalog text.
        /// </summary>
        /// <param name="size">The size tier; null means none.</param>
        /// <param name="valid">Whether the size is accepted.</param>
        [Theory]
        [InlineData(null, true)]
        [InlineData(1, true)]
        [InlineData(2, true)]
        [InlineData(3, true)]
        [InlineData(0, false)]
        [InlineData(4, false)]
        public void ModelSizeTier_IsOptionalAndOneToThree(int? size, bool valid)
        {
            var add = Model();
            add.SizeTier = size;
            var update = new AIModelUpdateDTO { Id = 1, DisplayName = "Model", SizeTier = size };

            Assert.Equal(valid, new AIModelDTOValidator().Validate(add).IsValid);
            Assert.Equal(valid, new AIModelUpdateDTOValidator().Validate(update).IsValid);
            if (!valid)
            {
                Assert.Contains(new AIModelDTOValidator().Validate(add).Errors, error => error.ErrorMessage == AIProviderMessages.SizeTierInvalid);
            }
        }

        /// <summary>
        /// A provider to add: a name, a lower case code and a public https base URL are valid (xAI Grok and Groq).
        /// </summary>
        /// <param name="code">The code.</param>
        /// <param name="url">The base URL.</param>
        [Theory]
        [InlineData("xai", "https://api.x.ai/v1")]
        [InlineData("groq", "https://api.groq.com/openai/v1")]
        [InlineData("deep-seek-2", "https://api.deepseek.com")]
        public void AddProvider_ValidInput_IsValid(string code, string url)
        {
            Assert.True(new AIProviderAddDTOValidator().Validate(new AIProviderAddDTO { Name = "Provider", Code = code, BaseUrl = url }).IsValid);
        }

        /// <summary>
        /// Every refusal of a provider to add checks the exact catalog text: name, code (empty, too long, bad characters), and the base URL (empty, too long, http, credentials, query, localhost, private address).
        /// </summary>
        /// <param name="name">The name.</param>
        /// <param name="code">The code.</param>
        /// <param name="url">The base URL.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("", "xai", "https://api.x.ai/v1", AIProviderMessages.NameRequired)]
        [InlineData("N", "", "https://api.x.ai/v1", AIProviderMessages.CodeRequired)]
        [InlineData("N", "XAI", "https://api.x.ai/v1", AIProviderMessages.CodeInvalid)]
        [InlineData("N", "my provider", "https://api.x.ai/v1", AIProviderMessages.CodeInvalid)]
        [InlineData("N", "x_y", "https://api.x.ai/v1", AIProviderMessages.CodeInvalid)]
        [InlineData("N", "xai", "", AIProviderMessages.BaseUrlRequired)]
        [InlineData("N", "xai", "http://api.x.ai/v1", AIProviderMessages.BaseUrlNotHttps)]
        [InlineData("N", "xai", "https://user:pw@api.x.ai/v1", AIProviderMessages.BaseUrlHasCredentials)]
        [InlineData("N", "xai", "https://api.x.ai/v1?key=1", AIProviderMessages.BaseUrlHasQueryOrFragment)]
        [InlineData("N", "xai", "https://localhost/v1", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("N", "xai", "https://10.0.0.5/v1", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("N", "xai", "https://169.254.169.254/v1", AIProviderMessages.BaseUrlForbidden)]
        public void AddProvider_BadInput_IsRefused(string name, string code, string url, string message)
        {
            var result = new AIProviderAddDTOValidator().Validate(new AIProviderAddDTO { Name = name, Code = code, BaseUrl = url });

            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        /// <summary>
        /// A name, code and base URL that are too long are refused with their texts.
        /// </summary>
        [Fact]
        public void AddProvider_TooLong_IsRefused()
        {
            Assert.Contains(new AIProviderAddDTOValidator().Validate(new AIProviderAddDTO { Name = new string('n', AIProviderLimits.ProviderNameMaxLength + 1), Code = "xai", BaseUrl = "https://api.x.ai/v1" }).Errors, error => error.ErrorMessage == AIProviderMessages.NameTooLong);
            Assert.Contains(new AIProviderAddDTOValidator().Validate(new AIProviderAddDTO { Name = "N", Code = new string('a', AIProviderLimits.ProviderCodeMaxLength + 1), BaseUrl = "https://api.x.ai/v1" }).Errors, error => error.ErrorMessage == AIProviderMessages.CodeTooLong);
            Assert.Contains(new AIProviderAddDTOValidator().Validate(new AIProviderAddDTO { Name = "N", Code = "xai", BaseUrl = "https://api.x.ai/" + new string('p', AIProviderLimits.BaseUrlMaxLength) }).Errors, error => error.ErrorMessage == AIProviderMessages.BaseUrlTooLong);
        }
    }
}
