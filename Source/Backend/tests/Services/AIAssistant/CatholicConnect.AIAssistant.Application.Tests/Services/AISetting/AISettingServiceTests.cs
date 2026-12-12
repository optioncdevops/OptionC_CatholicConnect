namespace CatholicConnect.AIAssistant.Application.Tests.Services.AISetting
{
    /// <summary>
    /// Tests for <see cref="AISettingService"/>: the list shows every catalog setting with its value, default and override flag; a save is validated again on the server, stored in canonical form and applied at
    /// once; a reset removes one or every stored value; an unknown code (a security pin) is refused; no user is 401 and a failure is 500 and logged. Every outcome asserts the status code and the exact message.
    /// </summary>
    public class AISettingServiceTests
    {
        private readonly FakeAISettingRepository _repository = new();
        private readonly FakeAISettingStore _store = new();
        private readonly CapturingLogger<AISettingService> _logger = new();

        private AISettingService Service(UserContextData? user = null)
        {
            return new AISettingService(_repository, _store, user ?? TestUsers.SignedIn(), _logger);
        }

        private static AISettingUpdateDTO Update(params (string Code, string Value)[] items)
        {
            return new AISettingUpdateDTO { Settings = [.. items.Select(item => new AISettingValueDTO { Code = item.Code, Value = item.Value })] };
        }

        /// <summary>
        /// The list holds every catalog setting in catalog order with the catalog texts; with nothing stored every value is the base value and none is overridden.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAISettingListAsync_NothingStored_ListsEveryCatalogSettingAsNotOverridden()
        {
            _store.BaseValues[nameof(AIChatSetting.MaxOutputTokens)] = "700";

            var result = await Service().GetAISettingListAsync();

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            var list = Assert.IsType<List<AISettingResult>>(result.ResultData);
            Assert.Equal(AISettingCatalog.All.Select(item => item.Code), list.Select(item => item.Code));
            Assert.All(list, item => Assert.False(item.IsOverridden));
            var tokens = list.Single(item => item.Code == nameof(AIChatSetting.MaxOutputTokens));
            Assert.Equal("700", tokens.Value);
            Assert.Equal("1024", tokens.DefaultValue);
            Assert.Equal((AISettingGroups.Answers, "Maximum Answer Tokens", AISettingTypes.Int, 1m, 64000m, true), (tokens.Group, tokens.Label, tokens.Type, tokens.Min, tokens.Max, tokens.AppliesLive));
            Assert.False(list.Single(item => item.Code == nameof(AIChatSetting.SendsPerMinutePerUser)).AppliesLive);
        }

        /// <summary>
        /// A stored value is shown as the current value and flagged overridden; a stored row that is not valid (a hand edit of the table) is shown as not overridden with the base value, and the security pins are
        /// never listed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAISettingListAsync_StoredValues_AreShownOverriddenAndInvalidRowsAreNot()
        {
            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "2048";
            _repository.Stored[nameof(AIChatSetting.HistoryMessages)] = "garbage";
            _repository.Stored[nameof(AIChatSetting.AnthropicBaseUrl)] = "https://evil.example.com";

            var result = await Service().GetAISettingListAsync();

            var list = Assert.IsType<List<AISettingResult>>(result.ResultData);
            Assert.Equal(("2048", true), (list.Single(item => item.Code == "MaxOutputTokens").Value, list.Single(item => item.Code == "MaxOutputTokens").IsOverridden));
            Assert.Equal(("6", false), (list.Single(item => item.Code == "HistoryMessages").Value, list.Single(item => item.Code == "HistoryMessages").IsOverridden));
            Assert.DoesNotContain(list, item => item.Code is "AnthropicBaseUrl" or "AllowedProviderHosts" or "AllowedReplyHosts");
            Assert.Equal(1, list.Count(item => item.IsOverridden));
        }

        /// <summary>
        /// A save stores the canonical form of every value, refreshes the values the service uses and answers 200 with the standard saved message; only the codes sent are saved.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAISettingListAsync_ValidValues_AreSavedInCanonicalFormAndApplied()
        {
            var result = await Service().UpdateAISettingListAsync(Update(("MaxOutputTokens", " 2048 "), ("FaqSimilarityThreshold", "0.90"), ("ConciseAnswers", "FALSE"), ("AnthropicVersion", " 2024-01-01 ")));

            Assert.Equal((ErrorCodes.Success, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(["MaxOutputTokens=2048", "FaqSimilarityThreshold=0.9", "ConciseAnswers=false", "AnthropicVersion=2024-01-01"], _repository.LastSave!.Settings.Select(item => item.Code + "=" + item.Value));
            Assert.Equal(4, _repository.Stored.Count);
            Assert.Equal(1, _store.Refreshes);
        }

        /// <summary>
        /// A value that does not fit answers 400 with the sentence that names the setting; nothing is stored and nothing is refreshed, and a whole save with one bad item is refused as a whole.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="value">The value sent.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("MaxOutputTokens", "abc", "Maximum Answer Tokens must be a whole number.")]
        [InlineData("MaxOutputTokens", "0", "Maximum Answer Tokens must be between 1 and 64000.")]
        [InlineData("ConciseAnswers", "maybe", "Ask For Short Answers must be on or off.")]
        [InlineData("FaqSimilarityThreshold", "2", "FAQ Similarity Threshold must be between 0.01 and 1.")]
        [InlineData("AnthropicBaseUrl", "https://evil.example.com", "This setting is not known.")]
        [InlineData("AllowedProviderHosts", "x", "This setting is not known.")]
        [InlineData("AllowedReplyHosts", "x", "This setting is not known.")]
        public async Task UpdateAISettingListAsync_InvalidItem_Answers400AndSavesNothing(string code, string value, string message)
        {
            var result = await Service().UpdateAISettingListAsync(Update(("HistoryMessages", "8"), (code, value)));

            Assert.Equal((ErrorCodes.BadRequest, message), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_repository.Stored);
            Assert.DoesNotContain(nameof(IAISettingRepository.UpdateAISettingListAsync), _repository.Calls);
            Assert.Equal(0, _store.Refreshes);
        }

        /// <summary>
        /// An empty list and a code sent twice are refused with 400 and their messages.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAISettingListAsync_EmptyOrDuplicate_Answers400()
        {
            var empty = await Service().UpdateAISettingListAsync(Update());
            var duplicate = await Service().UpdateAISettingListAsync(Update(("HistoryMessages", "8"), ("HistoryMessages", "10")));

            Assert.Equal((ErrorCodes.BadRequest, AISettingMessages.SettingsRequired), (empty.StatusCode, empty.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, AISettingMessages.DuplicateCode), (duplicate.StatusCode, duplicate.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>
        /// Resetting one setting removes its stored value, refreshes the values and answers 200; a setting with no stored value answers 200 with its own message; an unknown code answers 400.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ResetAISettingAsync_RemovesTheValueOrSaysItAlreadyUsesTheDefault()
        {
            _repository.Stored["HistoryMessages"] = "8";

            var removed = await Service().ResetAISettingAsync(new AISettingCodeDTO { Code = "HistoryMessages" });
            var again = await Service().ResetAISettingAsync(new AISettingCodeDTO { Code = "HistoryMessages" });
            var unknown = await Service().ResetAISettingAsync(new AISettingCodeDTO { Code = "AnthropicBaseUrl" });

            Assert.Equal((ErrorCodes.Success, AISettingMessages.SettingReset), (removed.StatusCode, removed.StatusMessage));
            Assert.Equal((ErrorCodes.Success, AISettingMessages.SettingAlreadyDefault), (again.StatusCode, again.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, AISettingMessages.UnknownCode), (unknown.StatusCode, unknown.StatusMessage));
            Assert.Empty(_repository.Stored);
            Assert.Equal(2, _store.Refreshes);
        }

        /// <summary>
        /// Resetting every setting removes every stored value and refreshes the values; with nothing stored it still answers 200.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ResetAISettingListAsync_RemovesEveryStoredValue()
        {
            _repository.Stored["HistoryMessages"] = "8";
            _repository.Stored["MaxOutputTokens"] = "2000";

            var first = await Service().ResetAISettingListAsync();
            var second = await Service().ResetAISettingListAsync();

            Assert.Equal((ErrorCodes.Success, AISettingMessages.AllSettingsReset), (first.StatusCode, first.StatusMessage));
            Assert.Equal((ErrorCodes.Success, AISettingMessages.AllSettingsReset), (second.StatusCode, second.StatusMessage));
            Assert.Empty(_repository.Stored);
            Assert.Equal(2, _store.Refreshes);
        }

        /// <summary>
        /// A request without a user is answered 401 by every method before any data is touched.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_WithoutAUser_Answers401AndTouchesNothing()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetAISettingListAsync(),
                await service.UpdateAISettingListAsync(Update(("HistoryMessages", "8"))),
                await service.ResetAISettingAsync(new AISettingCodeDTO { Code = "HistoryMessages" }),
                await service.ResetAISettingListAsync()
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _store.Refreshes);
        }

        /// <summary>
        /// A failing database answers 500 with the standard text for every method, and the log carries codes and counts, never a value.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_WhenTheDatabaseFails_Answers500AndLogsNoValue()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetAISettingListAsync(),
                await service.UpdateAISettingListAsync(Update(("AnthropicVersion", "secret-looking-value"))),
                await service.ResetAISettingAsync(new AISettingCodeDTO { Code = "HistoryMessages" }),
                await service.ResetAISettingListAsync()
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(4, _logger.Entries.Count);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("secret-looking-value", StringComparison.Ordinal));
        }
    }
}
