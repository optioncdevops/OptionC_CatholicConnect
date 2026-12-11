namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomerKey
{
    /// <summary>
    /// Tests for the token limit and model rules every key input carries (<see cref="AIKeyLimitModelDTOValidator"/>, included by the own key, the platform key and the key edit validators): a limit from 0 to
    /// 1,000,000,000,000, a period of 1 or 2, at most 50 distinct positive model ids and up to 20 new model codes that follow the model code pattern of the AI Providers page. Each refusal checks the exact text.
    /// </summary>
    public class AIKeyLimitValidatorTests
    {
        private static AIKeyUpdateDTO Valid()
        {
            return new AIKeyUpdateDTO { Id = 7, TokenLimit = 1_000_000, LimitPeriod = AIKeyLimits.PeriodMonthly, ModelIds = [1, 2], NewModelCodes = ["gemini-2.5-flash", "openai/gpt-oss-120b"] };
        }

        /// <summary>
        /// No limit (null or 0), the largest limit, a limit with no period, both periods and an empty model set are valid.
        /// </summary>
        [Fact]
        public void Update_ValidInputs_AreValid()
        {
            var noLimit = new AIKeyUpdateDTO { Id = 7 };
            var zero = new AIKeyUpdateDTO { Id = 7, TokenLimit = 0 };
            var top = new AIKeyUpdateDTO { Id = 7, TokenLimit = AIKeyLimits.TokenLimitMax, LimitPeriod = AIKeyLimits.PeriodTotal };
            var noPeriod = new AIKeyUpdateDTO { Id = 7, TokenLimit = 5000 };
            var empty = new AIKeyUpdateDTO { Id = 7, ModelIds = [] };

            Assert.True(new AIKeyUpdateDTOValidator().Validate(Valid()).IsValid);
            AIKeyUpdateDTO[] inputs = [noLimit, zero, top, noPeriod, empty];
            Assert.All(inputs, input => Assert.True(new AIKeyUpdateDTOValidator().Validate(input).IsValid));
        }

        /// <summary>
        /// A negative limit and one above the maximum are refused.
        /// </summary>
        /// <param name="limit">The token limit.</param>
        [Theory]
        [InlineData(-1L)]
        [InlineData(1_000_000_000_001L)]
        public void Limit_OutOfRange_IsRefused(long limit)
        {
            var input = Valid();
            input.TokenLimit = limit;

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == AICustomerKeyMessages.TokenLimitOutOfRange);
        }

        /// <summary>
        /// A period other than 1 or 2 is refused.
        /// </summary>
        /// <param name="period">The limit period.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(-1)]
        public void Period_NotTotalOrMonthly_IsRefused(int period)
        {
            var input = Valid();
            input.LimitPeriod = period;

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == AICustomerKeyMessages.LimitPeriodInvalid);
        }

        /// <summary>
        /// More than 50 models, a model id that is not positive and the same model twice are refused with their texts.
        /// </summary>
        [Fact]
        public void Models_TooManyBadIdOrDuplicate_AreRefused()
        {
            var tooMany = Valid();
            tooMany.ModelIds = [.. Enumerable.Range(1, AIKeyLimits.MaxModelsPerKey + 1)];
            var badId = Valid();
            badId.ModelIds = [1, 0];
            var duplicate = Valid();
            duplicate.ModelIds = [4, 4];
            var fifty = Valid();
            fifty.ModelIds = [.. Enumerable.Range(1, AIKeyLimits.MaxModelsPerKey)];
            fifty.NewModelCodes = null;

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(tooMany).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ModelsTooMany);
            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(badId).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ModelIdInvalid);
            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(duplicate).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ModelsDuplicate);
            Assert.True(new AIKeyUpdateDTOValidator().Validate(fifty).IsValid);
        }

        /// <summary>
        /// Several new model codes are valid: each is checked once trimmed, a code may hold a slash (openai/gpt-oss-120b), no list and an empty list mean "no new model", and exactly 20 codes are valid.
        /// </summary>
        [Fact]
        public void NewModelCodes_ValidLists_AreValid()
        {
            var several = Valid();
            several.NewModelCodes = ["  claude-x-1.0  ", "gpt-4.1-mini", "openai/gpt-oss-120b", "llama-3.1-8b-instant", "model:v2_a"];
            var none = Valid();
            none.NewModelCodes = null;
            var empty = Valid();
            empty.NewModelCodes = [];
            var twenty = Valid();
            twenty.NewModelCodes = [.. Enumerable.Range(1, AIKeyLimits.MaxNewModelCodes).Select(number => "model-" + number)];
            var longest = Valid();
            longest.NewModelCodes = [new string('a', AIProviderLimits.ModelCodeMaxLength)];

            Assert.True(new AIKeyUpdateDTOValidator().Validate(several).IsValid);
            Assert.True(new AIKeyUpdateDTOValidator().Validate(none).IsValid);
            Assert.True(new AIKeyUpdateDTOValidator().Validate(empty).IsValid);
            Assert.True(new AIKeyUpdateDTOValidator().Validate(twenty).IsValid);
            Assert.True(new AIKeyUpdateDTOValidator().Validate(longest).IsValid);
        }

        /// <summary>
        /// A code with a character a model code never has (a space inside, a comma, a leading dot, a blank, a null item) and a code over 100 characters are refused with their texts; one bad code among good ones refuses the list.
        /// </summary>
        /// <param name="code">The bad code.</param>
        [Theory]
        [InlineData("bad code!")]
        [InlineData("a,b")]
        [InlineData(".hidden")]
        [InlineData("has space")]
        [InlineData("   ")]
        [InlineData("")]
        [InlineData(null)]
        public void NewModelCodes_BadPattern_IsRefused(string? code)
        {
            var input = Valid();
            input.NewModelCodes = ["good-model", code!];

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == AIProviderMessages.ModelCodeInvalid);
        }

        /// <summary>
        /// A code longer than the 100 character column is refused with the too-long text.
        /// </summary>
        [Fact]
        public void NewModelCodes_TooLong_IsRefused()
        {
            var input = Valid();
            input.NewModelCodes = ["good-model", new string('a', AIProviderLimits.ModelCodeMaxLength + 1)];

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == AIProviderMessages.ModelCodeTooLong);
        }

        /// <summary>
        /// More than 20 new model codes are refused, and the same code twice is refused without regard to letter case or surrounding spaces.
        /// </summary>
        [Fact]
        public void NewModelCodes_TooManyOrDuplicate_AreRefused()
        {
            var tooMany = Valid();
            tooMany.NewModelCodes = [.. Enumerable.Range(1, AIKeyLimits.MaxNewModelCodes + 1).Select(number => "model-" + number)];
            var duplicate = Valid();
            duplicate.NewModelCodes = ["GPT-4o", "gpt-4.1", "gpt-4O"];
            var padded = Valid();
            padded.NewModelCodes = ["gpt-4o", "  gpt-4o "];

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(tooMany).Errors, error => error.ErrorMessage == AICustomerKeyMessages.NewModelCodesTooMany);
            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(duplicate).Errors, error => error.ErrorMessage == AICustomerKeyMessages.NewModelCodesDuplicate);
            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(padded).Errors, error => error.ErrorMessage == AICustomerKeyMessages.NewModelCodesDuplicate);
        }

        /// <summary>
        /// The chosen model ids and the new model codes together are capped at 50: 30 ids and 20 codes pass, 31 ids and 20 codes are refused with the "at most 50 models" text.
        /// </summary>
        [Fact]
        public void NewModelCodes_TogetherWithModelIds_AreCappedAtFifty()
        {
            var fifty = Valid();
            fifty.ModelIds = [.. Enumerable.Range(1, AIKeyLimits.MaxModelsPerKey - AIKeyLimits.MaxNewModelCodes)];
            fifty.NewModelCodes = [.. Enumerable.Range(1, AIKeyLimits.MaxNewModelCodes).Select(number => "model-" + number)];
            var fiftyOne = Valid();
            fiftyOne.ModelIds = [.. Enumerable.Range(1, AIKeyLimits.MaxModelsPerKey - AIKeyLimits.MaxNewModelCodes + 1)];
            fiftyOne.NewModelCodes = fifty.NewModelCodes;

            Assert.True(new AIKeyUpdateDTOValidator().Validate(fifty).IsValid);
            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(fiftyOne).Errors, error => error.ErrorMessage == AICustomerKeyMessages.ModelsTooMany);
        }

        /// <summary>
        /// The own key and the platform key validators include the same new model code rules.
        /// </summary>
        [Fact]
        public void NewModelCodes_AreCheckedOnTheOwnKeyAndThePlatformKeyToo()
        {
            var own = new AICustomerApiKeyDTO { AccountId = 1, ProviderId = 1, ApiKey = "sk-ant-0123456789", NewModelCodes = ["ok-1", "OK-1"] };
            var platform = new AIPlatformKeyDTO { ProviderId = 1, Label = "Key", ApiKey = "sk-ant-0123456789", NewModelCodes = ["bad code"] };

            Assert.Contains(new AICustomerApiKeyDTOValidator().Validate(own).Errors, error => error.ErrorMessage == AICustomerKeyMessages.NewModelCodesDuplicate);
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(platform).Errors, error => error.ErrorMessage == AIProviderMessages.ModelCodeInvalid);
        }

        /// <summary>
        /// The edit needs a positive key id; the own key and the platform key validators apply the same limit and model rules.
        /// </summary>
        [Fact]
        public void Update_NoKeyId_IsRefused_AndTheKeyValidatorsIncludeTheLimitRules()
        {
            var noId = Valid();
            noId.Id = 0;
            var own = new AICustomerApiKeyDTO { AccountId = 1, ProviderId = 1, ApiKey = "sk-ant-0123456789", TokenLimit = -5 };
            var platform = new AIPlatformKeyDTO { ProviderId = 1, Label = "Key", ApiKey = "sk-ant-0123456789", LimitPeriod = 9 };

            Assert.Contains(new AIKeyUpdateDTOValidator().Validate(noId).Errors, error => error.ErrorMessage == AICustomerKeyMessages.KeyIdRequired);
            Assert.Contains(new AICustomerApiKeyDTOValidator().Validate(own).Errors, error => error.ErrorMessage == AICustomerKeyMessages.TokenLimitOutOfRange);
            Assert.Contains(new AIPlatformKeyDTOValidator().Validate(platform).Errors, error => error.ErrorMessage == AICustomerKeyMessages.LimitPeriodInvalid);
        }
    }
}
