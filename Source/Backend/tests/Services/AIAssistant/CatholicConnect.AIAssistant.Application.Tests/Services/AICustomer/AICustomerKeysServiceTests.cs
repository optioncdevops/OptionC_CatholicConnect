namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomer
{
    /// <summary>
    /// Tests for the keys of a customer in <see cref="AICustomerService"/> (owner decision 2026-12-08: many keys per customer, own client keys and linked platform keys): the key list, the link and the switch of a platform
    /// key with the exact status code and message of every outcome, the status reason text of the list and of the detail, and that a customer with two providers keeps both keys in the detail.
    /// </summary>
    public class AICustomerKeysServiceTests
    {
        private readonly FakeAICustomerRepository _repository = new();

        private AICustomerService Service(UserContextData? user = null)
        {
            return new AICustomerService(_repository, user ?? TestUsers.SignedIn(), NullLogger<AICustomerService>.Instance);
        }

        /// <summary>
        /// The key list passes the query on and returns the keys of two providers (an own Gemini key and a linked platform Grok key) as the repository read them.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAccountKeyListAsync_TwoProviders_ReturnsBothKeys()
        {
            _repository.Keys =
            [
                new AIAccountKeyResult { KeyId = 7, Source = 2, ProviderId = 1, ProviderName = "Gemini", IsLinkActive = true, UsedForProvider = true },
                new AIAccountKeyResult { KeyId = 8, Source = 1, ProviderId = 4, ProviderName = "xAI Grok", IsLinkActive = true, UsedForProvider = true }
            ];
            var query = new AIAccountKeyQueryDTO { AccountId = 5 };

            var result = await Service().GetAIAccountKeyListAsync(query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal([7, 8], Assert.IsType<List<AIAccountKeyResult>>(result.ResultData).Select(key => key.KeyId));
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>
        /// The key list is refused without a user (401, nothing read) and a repository failure answers 500 with the standard message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAccountKeyListAsync_NoUserAndFailure_AreRefused()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetAIAccountKeyListAsync(new AIAccountKeyQueryDTO { AccountId = 5 });
            _repository.Throws = true;
            var failed = await Service().GetAIAccountKeyListAsync(new AIAccountKeyQueryDTO { AccountId = 5 });

            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            Assert.Equal(1, _repository.Calls);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        /// <summary>
        /// Every outcome of linking a platform key maps to its status code and sentence-case message: linked 201, already linked 200 (idempotent), no such account 404, not a platform key 400, key not active and provider not active 422.
        /// </summary>
        /// <param name="rows">The outcome the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(AIAccountKeyOutcome.Unchanged, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AIAccountKeyOutcome.AccountNotFound, ErrorCodes.NotFound, AICustomerMessages.AccountNotFound)]
        [InlineData(AIAccountKeyOutcome.NotPlatformKey, ErrorCodes.BadRequest, AICustomerMessages.PlatformCredentialInvalid)]
        [InlineData(AIAccountKeyOutcome.KeyNotActive, ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyNotActive)]
        [InlineData(AIAccountKeyOutcome.ProviderNotActive, ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyProviderNotActive)]
        public async Task AddAIAccountPlatformKeyAsync_Outcome_MapsToStatusAndMessage(int rows, int code, string message)
        {
            _repository.Linked = new AIRowsAffectedResult { RowsAffected = rows };
            var input = new AIAccountPlatformKeyDTO { AccountId = 5, CredentialId = 8 };

            var result = await Service().AddAIAccountPlatformKeyAsync(input);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>
        /// Linking is refused without a user (401, nothing written) and a repository failure answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIAccountPlatformKeyAsync_NoUserAndFailure_AreRefused()
        {
            var anonymous = await Service(TestUsers.Anonymous()).AddAIAccountPlatformKeyAsync(new AIAccountPlatformKeyDTO { AccountId = 5, CredentialId = 8 });
            _repository.Throws = true;
            var failed = await Service().AddAIAccountPlatformKeyAsync(new AIAccountPlatformKeyDTO { AccountId = 5, CredentialId = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(1, _repository.Calls);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        /// <summary>
        /// Every outcome of switching a link maps to its status code and message: done 200, no such link 404 (its own text), no such account 404, key not active and provider not active 422.
        /// </summary>
        /// <param name="rows">The outcome the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AIAccountKeyOutcome.Unchanged, ErrorCodes.NotFound, AICustomerMessages.PlatformKeyLinkNotFound)]
        [InlineData(AIAccountKeyOutcome.AccountNotFound, ErrorCodes.NotFound, AICustomerMessages.AccountNotFound)]
        [InlineData(AIAccountKeyOutcome.KeyNotActive, ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyNotActive)]
        [InlineData(AIAccountKeyOutcome.ProviderNotActive, ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyProviderNotActive)]
        public async Task UpdateAIAccountPlatformKeyAsync_Outcome_MapsToStatusAndMessage(int rows, int code, string message)
        {
            _repository.Switched = new AIRowsAffectedResult { RowsAffected = rows };
            var input = new AIAccountPlatformKeyUpdateDTO { AccountId = 5, CredentialId = 8, IsActive = false };

            var result = await Service().UpdateAIAccountPlatformKeyAsync(input);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>
        /// Switching a link is refused without a user (401) and a repository failure answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIAccountPlatformKeyAsync_NoUserAndFailure_AreRefused()
        {
            var anonymous = await Service(TestUsers.Anonymous()).UpdateAIAccountPlatformKeyAsync(new AIAccountPlatformKeyUpdateDTO { AccountId = 5, CredentialId = 8 });
            _repository.Throws = true;
            var failed = await Service().UpdateAIAccountPlatformKeyAsync(new AIAccountPlatformKeyUpdateDTO { AccountId = 5, CredentialId = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(1, _repository.Calls);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        /// <summary>
        /// The API writes the status reason text of every row of the list from the catalog (sentence case), empty for an Active or Warning customer; the reason code itself is passed through.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerListAsync_WritesTheStatusReasonText()
        {
            _repository.Page = new PagedResult<AICustomerItemResult>
            {
                Items =
                [
                    new AICustomerItemResult { Id = 1, Status = 1, StatusReason = AICustomerStatusReason.None },
                    new AICustomerItemResult { Id = 2, Status = 3, StatusReason = 1 },
                    new AICustomerItemResult { Id = 3, Status = 3, StatusReason = AICustomerStatusReason.NoUsableKey },
                    new AICustomerItemResult { Id = 4, Status = 3, StatusReason = AICustomerStatusReason.NoAllowedModel },
                    new AICustomerItemResult { Id = 5, Status = 3, StatusReason = AICustomerStatusReason.KeyLimitReached },
                    new AICustomerItemResult { Id = 6, Status = 4, StatusReason = AICustomerStatusReason.Disabled }
                ],
                TotalCount = 6
            };

            var result = await Service().GetAICustomerListAsync(new AICustomerQueryDTO());

            var items = Assert.IsType<PagedResult<AICustomerItemResult>>(result.ResultData).Items;
            Assert.Equal(["", "", "No usable key.", "No model for the keys' providers.", "The token limit of the key has been reached.", "Disabled."], items.Select(item => item.StatusReasonText));
            Assert.Equal([0, 1, 2, 3, 4, 5], items.Select(item => item.StatusReason));
        }

        /// <summary>
        /// The detail carries the status reason text of the account and BOTH keys (an own Gemini key and a linked platform Grok key) next to the models.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerByIdAsync_WritesTheReasonTextAndReturnsTheKeys()
        {
            _repository.Detail = new AICustomerDetailResult
            {
                Account = new AICustomerAccountResult { Id = 1, Status = 3, StatusReason = AICustomerStatusReason.NoAllowedModel },
                Keys = [new AIAccountKeyResult { KeyId = 7, ProviderName = "Gemini" }, new AIAccountKeyResult { KeyId = 8, ProviderName = "xAI Grok", Source = 1 }]
            };

            var result = await Service().GetAICustomerByIdAsync(new AICustomerKeyDTO { Id = 1 });

            var detail = Assert.IsType<AICustomerDetailResult>(result.ResultData);
            Assert.Equal("No model for the keys' providers.", detail.Account.StatusReasonText);
            Assert.Equal(["Gemini", "xAI Grok"], detail.Keys.Select(key => key.ProviderName));
        }

        /// <summary>
        /// An unknown reason code, the "none" code and the retired code 1 give an empty text; every other known code has a non-empty sentence ending with a period.
        /// </summary>
        /// <param name="reason">The reason code.</param>
        /// <param name="empty">Whether the text must be empty.</param>
        [Theory]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(2, false)]
        [InlineData(3, false)]
        [InlineData(4, false)]
        [InlineData(5, false)]
        [InlineData(6, true)]
        [InlineData(-1, true)]
        public void StatusReasonTexts_GetText_IsEmptyOnlyForNoneAndUnknown(int reason, bool empty)
        {
            string text = AICustomerStatusReasonTexts.GetText(reason);

            Assert.Equal(empty, text.Length == 0);
            Assert.True(empty || text.EndsWith('.'));
        }
    }
}
