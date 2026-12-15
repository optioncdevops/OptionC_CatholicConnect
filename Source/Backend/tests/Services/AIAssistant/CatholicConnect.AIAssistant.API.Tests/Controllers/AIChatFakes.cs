namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// A fake IAIKeyTestService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAIKeyTestService: IAIKeyTestService
    {
        /// <summary>Gets or sets the answer every method returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>
        /// Records a key test call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> TestAIKeyAsync(AIKeyTestDTO input)
        {
            Calls.Add(nameof(TestAIKeyAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a test message call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendAICustomerTestMessageAsync(AICustomerTestMessageDTO input)
        {
            Calls.Add(nameof(SendAICustomerTestMessageAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// A fake IAIChatService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAIChatService: IAIChatService
    {
        /// <summary>Gets or sets the answer every method returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>
        /// Records a conversation list call.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIChatConversationListAsync(AIChatConversationQueryDTO query)
        {
            Calls.Add(nameof(GetAIChatConversationListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a conversation read call.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIChatConversationByIdAsync(AIChatConversationKeyDTO key)
        {
            Calls.Add(nameof(GetAIChatConversationByIdAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a start call.
        /// </summary>
        /// <param name="input">The optional input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StartAIChatConversationAsync(AIChatStartConversationDTO? input)
        {
            Calls.Add(nameof(StartAIChatConversationAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a send call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendAIChatMessageAsync(AIChatMessageDTO input)
        {
            Calls.Add(nameof(SendAIChatMessageAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a rename call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RenameAIChatConversationAsync(AIChatRenameDTO input)
        {
            Calls.Add(nameof(RenameAIChatConversationAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a favorite change.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetAIChatConversationFavoriteAsync(AIChatFavoriteDTO input)
        {
            Calls.Add(nameof(SetAIChatConversationFavoriteAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a removal from the history.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ArchiveAIChatConversationAsync(AIChatConversationKeyDTO key)
        {
            Calls.Add(nameof(ArchiveAIChatConversationAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a rating call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAIChatFeedbackAsync(AIChatFeedbackDTO input)
        {
            Calls.Add(nameof(SaveAIChatFeedbackAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a model list call.
        /// </summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIChatModelListAsync()
        {
            Calls.Add(nameof(GetAIChatModelListAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// A fake IAIActionService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAIActionService: IAIActionService
    {
        /// <summary>Gets or sets the answer every decision returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument a decision received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>
        /// Not used by the controller tests.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <returns>An empty offer.</returns>
        public Task<AIActionOffer> GetOfferedActionsAsync(string portal)
        {
            return Task.FromResult(new AIActionOffer());
        }

        /// <summary>
        /// Not used by the controller tests.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="message">The message.</param>
        /// <param name="language">The language.</param>
        /// <returns>No notice.</returns>
        public Task<string?> GetAccessNoticeAsync(string portal, string message, string language)
        {
            return Task.FromResult<string?>(null);
        }

        /// <summary>
        /// Not used by the controller tests.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="message">The message.</param>
        /// <returns>No form.</returns>
        public Task<AIActionFormResult?> GetFormOpenAsync(string portal, string message)
        {
            return Task.FromResult<AIActionFormResult?>(null);
        }

        /// <summary>
        /// Not used by the controller tests.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="message">The message.</param>
        /// <returns>No offer.</returns>
        public Task<AIHowToOffer?> GetHowToOfferAsync(string portal, string message)
        {
            return Task.FromResult<AIHowToOffer?>(null);
        }

        /// <summary>
        /// Not used by the controller tests.
        /// </summary>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>No cards.</returns>
        public Task<List<AIActionCardResult>> GetCardsAsync(long conversationId, int accountId)
        {
            return Task.FromResult(new List<AIActionCardResult>());
        }

        /// <summary>
        /// Not used by the controller tests.
        /// </summary>
        /// <param name="request">The proposal.</param>
        /// <returns>No card.</returns>
        public Task<AIActionCardResult?> CreateProposalAsync(AIActionProposalRequest request)
        {
            return Task.FromResult<AIActionCardResult?>(null);
        }

        /// <summary>
        /// Records an approval.
        /// </summary>
        /// <param name="key">The card.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveAIChatActionAsync(AIChatActionKeyDTO key)
        {
            Calls.Add(nameof(ApproveAIChatActionAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a rejection.
        /// </summary>
        /// <param name="key">The card.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectAIChatActionAsync(AIChatActionKeyDTO key)
        {
            Calls.Add(nameof(RejectAIChatActionAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records the read of the forms.
        /// </summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIChatActionFormListAsync()
        {
            Calls.Add(nameof(GetAIChatActionFormListAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a prepared form.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrepareAIChatActionAsync(AIChatActionPrepareDTO input)
        {
            Calls.Add(nameof(PrepareAIChatActionAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
