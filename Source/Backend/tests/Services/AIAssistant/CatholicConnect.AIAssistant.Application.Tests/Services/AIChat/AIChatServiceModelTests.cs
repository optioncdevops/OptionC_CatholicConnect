namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the model choice of <see cref="AIChatService"/> (owner decision 2026-12-08: the chat user can pick one of the models of the organization): the default model when no model is asked for, a
    /// requested model that the access answer allows (the provider is called with ITS code and the usage row, its weights and its cost use it), a requested model that is not allowed (422, no model call, no
    /// usage row: unknown, inactive, of another provider and outside the staff's choice all come back from the database as "not allowed"), the account with exactly one model, the list of models for the picker and
    /// that the account never comes from the request.
    /// </summary>
    public class AIChatServiceModelTests
    {
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _modelCall = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        private AIChatService Service(UserContextData? user = null)
        {
            return new AIChatService(_repository, _calls, _modelCall, _faq, user ?? ChatTestData.ParishUser(), Options.Create(new AIChatSetting()), new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), new FakeNavigationService(), _logger);
        }

        private static AIChatReplyResult Reply(ResultArgs result)
        {
            return Assert.IsType<AIChatReplyResult>(result.ResultData);
        }

        /// <summary>
        /// With no ModelId the account's default model answers: its code reaches the provider, the request to the database names no model, the usage row uses its id and the answer names it (id, name, size).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_NoModelId_UsesTheAccountDefaultAndNamesIt()
        {
            var result = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(Assert.Single(_repository.AccessRequests).RequestedModelId);
            Assert.Equal("model-from-the-database", Assert.Single(_modelCall.Requests).ModelCode);
            Assert.Equal(3, Assert.Single(_calls.Usage).ModelId);
            var reply = Reply(result);
            Assert.Equal((3, "Small model", 1), (reply.ModelId, reply.ModelName, reply.ModelSizeTier));
        }

        /// <summary>
        /// A requested model the access answer allows is passed to the database as the requested model, the provider is called with the code of THAT model, and the usage row (and so its token weights and cost, which
        /// SQL Server takes per model) is recorded for it; the answer names it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_AllowedRequestedModel_CallsAndRecordsThatModel()
        {
            _repository.Access!.ModelId = 8;
            _repository.Access.ModelCode = "large-model-code";
            _repository.Access.ModelDisplayName = "Large model";
            _repository.Access.ModelSizeTier = 3;
            _repository.Access.RequestedModelAllowed = true;

            var result = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 8 });

            Assert.Equal(8, Assert.Single(_repository.AccessRequests).RequestedModelId);
            Assert.Equal("large-model-code", Assert.Single(_modelCall.Requests).ModelCode);
            Assert.Equal(8, Assert.Single(_calls.Usage).ModelId);
            var reply = Reply(result);
            Assert.Equal((8, "Large model", 3), (reply.ModelId, reply.ModelName, reply.ModelSizeTier));
        }

        /// <summary>
        /// A requested model the account may not use (not in the allowed set: another provider, inactive, outside the staff's choice) answers 422 with the catalog text, calls no model, records no usage, stores
        /// no message and does not even look in the FAQ.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ModelNotAllowed_IsRefusedWithNoCallAndNoUsage()
        {
            _repository.Access!.RequestedModelAllowed = false;

            var result = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 99 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("This model is not available for your organization.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_calls.Usage);
            Assert.Empty(_repository.Stored);
            Assert.Empty(_repository.Started);
            Assert.Empty(_faq.Lookups);
        }

        /// <summary>
        /// The "not allowed" flag only matters when a model was asked for: with no ModelId a false flag changes nothing, and a block by the token limit still answers the block text before the model check.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FlagWithoutAModel_IsIgnored_AndTheLimitBlockComesFirst()
        {
            _repository.Access!.RequestedModelAllowed = false;
            var noModel = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?" });
            _repository.Access.ReasonCode = (int)AIAssistantReason.LimitReached;
            var blocked = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 99 });

            Assert.Equal(ErrorCodes.Success, noModel.StatusCode);
            Assert.True(Reply(blocked).IsBlocked);
            Assert.Equal(ErrorCodes.Success, blocked.StatusCode);
        }

        /// <summary>
        /// An organization with exactly one allowed model: its list has one entry, flagged as the default, and a message that asks for that model is answered.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OneModelAccount_ListsOneModelAndAnswersIt()
        {
            _repository.Access!.AllowedModelCount = 1;
            _repository.ChatModels = [new AIChatModelResult { Id = 3, DisplayName = "Only model", SizeTier = 2, IsDefault = true }];

            var list = await Service().GetAIChatModelListAsync();
            var answered = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 3 });

            var models = Assert.IsType<List<AIChatModelResult>>(list.ResultData);
            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, list.StatusMessage);
            var only = Assert.Single(models);
            Assert.True(only.IsDefault);
            Assert.Equal(ErrorCodes.Success, answered.StatusCode);
        }

        /// <summary>
        /// The model list reads the account and the key from the ACCESS ANSWER (never from the request: the action has no input), returns the list with the default flagged, and gives an empty list when the access has no key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIChatModelListAsync_UsesTheResolvedAccountAndKey()
        {
            _repository.ChatModels =
            [
                new AIChatModelResult { Id = 3, DisplayName = "Small model", SizeTier = 1, IsDefault = true },
                new AIChatModelResult { Id = 8, DisplayName = "Large model", SizeTier = 3, IsDefault = false }
            ];

            var result = await Service().GetAIChatModelListAsync();
            _repository.Access!.CredentialId = null;
            var noKey = await Service().GetAIChatModelListAsync();

            Assert.Equal(5, Assert.Single(_repository.ModelListRequests));
            Assert.Equal(["Small model", "Large model"], Assert.IsType<List<AIChatModelResult>>(result.ResultData).Select(model => model.DisplayName));
            Assert.Empty(Assert.IsType<List<AIChatModelResult>>(noKey.ResultData));
            Assert.Equal((11, 22, 31), (_repository.AccessRequests[0].DioceseId, _repository.AccessRequests[0].ParishId ?? 0, _repository.AccessRequests[0].UserId));
        }

        /// <summary>
        /// The model list refuses a user who may not use the assistant (403 with the reason text), a request with no user (401) and a database failure (500), and a user at the token limit may still read it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIChatModelListAsync_RefusalsAndFailures()
        {
            _repository.Access!.ReasonCode = (int)AIAssistantReason.UserNotAllowed;
            var refused = await Service().GetAIChatModelListAsync();
            _repository.Access.ReasonCode = (int)AIAssistantReason.LimitReached;
            var blocked = await Service().GetAIChatModelListAsync();
            var anonymous = await Service(TestUsers.Anonymous()).GetAIChatModelListAsync();
            var staff = await Service(new UserContextData { UserId = 7, DioceseId = 0 }).GetAIChatModelListAsync();
            _repository.Throws = true;
            var failed = await Service().GetAIChatModelListAsync();

            Assert.Equal(ErrorCodes.Forbidden, refused.StatusCode);
            Assert.Equal(ErrorCodes.Success, blocked.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, staff.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        /// <summary>
        /// Starting a conversation with a model that is not allowed answers 422 and starts nothing; with an allowed model, or none, it answers 201 and names the model the next message will use.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAIChatConversationAsync_ChecksTheRequestedModel()
        {
            _repository.Access!.RequestedModelAllowed = false;
            var refused = await Service().StartAIChatConversationAsync(new AIChatStartConversationDTO { ModelId = 99 });
            _repository.Access.RequestedModelAllowed = true;
            var allowed = await Service().StartAIChatConversationAsync(new AIChatStartConversationDTO { ModelId = 3 });
            var none = await Service().StartAIChatConversationAsync(new AIChatStartConversationDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, refused.StatusCode);
            Assert.Equal(AIChatMessages.ModelNotAvailable, refused.StatusMessage);
            Assert.Equal(2, _repository.Started.Count);
            Assert.Equal(3, _repository.AccessRequests[1].RequestedModelId);
            var started = Assert.IsType<AIChatStartResult>(allowed.ResultData);
            Assert.Equal((3, "Small model", 1), (started.ModelId, started.ModelName, started.ModelSizeTier));
            Assert.Equal(ErrorCodes.Created, none.StatusCode);
        }

        /// <summary>
        /// The request types never carry the account: the message has no account, diocese, parish or user field, and the access request is built from the token (diocese, parish, user), not from the request.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AccountNeverComesFromTheRequest()
        {
            Assert.DoesNotContain(typeof(AIChatMessageDTO).GetProperties(), property => property.Name.Contains("Account", StringComparison.Ordinal) || property.Name.Contains("Credential", StringComparison.Ordinal));
            Assert.Equal(["ModelId"], typeof(AIChatStartConversationDTO).GetProperties().Select(property => property.Name));

            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 3 });

            var access = Assert.Single(_repository.AccessRequests);
            Assert.Equal((11, 22, 31), (access.DioceseId, access.ParishId ?? 0, access.UserId));
            Assert.Equal(5, Assert.Single(_calls.Usage).AccountId);
        }

        /// <summary>
        /// MANY KEYS PER CUSTOMER: the access answer carries the key of the RESOLVED MODEL. A customer with a Gemini key (9) and a Grok key (31) that asks for the Grok model gets the Grok key and the Grok provider on
        /// the model call and on the usage row (the credential actually used), and the next message with a Gemini model uses the Gemini key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ModelOfAnotherProvider_UsesTheKeyOfThatModel()
        {
            _repository.Access!.ModelId = 21;
            _repository.Access.ModelCode = "grok-model-code";
            _repository.Access.CredentialId = 31;
            _repository.Access.ProviderId = 4;
            _repository.Access.ProviderCode = "xai";
            _repository.Access.RequestedModelAllowed = true;
            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 21 });

            var grokCall = Assert.Single(_modelCall.Requests);
            Assert.Equal((31, "grok-model-code"), (grokCall.CredentialId, grokCall.ModelCode));
            var grokUsage = Assert.Single(_calls.Usage);
            Assert.Equal((31, 4, 21), (grokUsage.CredentialId, grokUsage.ProviderId, grokUsage.ModelId));

            _repository.Access.ModelId = 3;
            _repository.Access.ModelCode = "gemini-model-code";
            _repository.Access.CredentialId = 9;
            _repository.Access.ProviderId = 1;
            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", ModelId = 3 });

            Assert.Equal([31, 9], _modelCall.Requests.Select(request => request.CredentialId));
            Assert.Equal([31, 9], _calls.Usage.Select(usage => usage.CredentialId));
        }

        /// <summary>
        /// The picker list of a customer with keys of two providers carries the provider name of each model and passes only the account of the access answer to the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIChatModelListAsync_ModelsOfTwoProviders_CarryTheirProviderName()
        {
            _repository.ChatModels =
            [
                new AIChatModelResult { Id = 3, DisplayName = "Small", SizeTier = 1, IsDefault = true, ProviderName = "Gemini" },
                new AIChatModelResult { Id = 21, DisplayName = "Medium", SizeTier = 2, IsDefault = false, ProviderName = "xAI Grok" }
            ];

            var result = await Service().GetAIChatModelListAsync();

            Assert.Equal(["Gemini", "xAI Grok"], Assert.IsType<List<AIChatModelResult>>(result.ResultData).Select(model => model.ProviderName));
            Assert.Equal(5, Assert.Single(_repository.ModelListRequests));
        }

        /// <summary>
        /// An answer from the FAQ names no model (nullable), whatever the account's default is.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FaqAnswer_NamesNoModel()
        {
            _faq.Answer = new AIFaqChatAnswer { FaqId = 4, AnswerText = "Open /families.", SavedTokens = 600 };

            var result = await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?" });

            var reply = Reply(result);
            Assert.True(reply.IsFromFaq);
            Assert.Null(reply.ModelId);
            Assert.Null(reply.ModelName);
            Assert.Null(reply.ModelSizeTier);
            Assert.Empty(_modelCall.Requests);
        }
    }
}