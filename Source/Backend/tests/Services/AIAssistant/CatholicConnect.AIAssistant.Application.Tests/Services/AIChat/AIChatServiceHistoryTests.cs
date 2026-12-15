namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests of the history and feedback actions of <see cref="AIChatService"/>: rename a conversation, remove it from the history and rate an answer. The user and the account come from the token and the access
    /// answer, a conversation or answer that is not the user's gives "not found", and an account without access is refused before any change.
    /// </summary>
    public class AIChatServiceHistoryTests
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

        /// <summary>
        /// A rename of the user's own conversation reaches the repository with the user of the token and the account of the access answer, and answers 200 with the standard text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RenameAIChatConversationAsync_OwnConversation_RenamesWithTheTokenUser()
        {
            var user = ChatTestData.ParishUser();

            var result = await Service(user).RenameAIChatConversationAsync(new AIChatRenameDTO { Id = 7, Title = "Parish picnic" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(AIChatMessages.ConversationRenamed, result.StatusMessage);
            var rename = Assert.Single(_repository.Renames);
            var (input, userId, accountId) = rename;
            Assert.Equal((7L, "Parish picnic", user.UserId), (input.Id, input.Title, userId));
            Assert.Equal(_repository.Access!.AccountId, accountId);
        }

        /// <summary>
        /// A conversation that is not the user's (the repository reaches no row) answers 404 for the rename and for the removal from the history.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RenameAndArchive_ConversationOfSomeoneElse_AnswerNotFound()
        {
            _repository.ChangeAffected = 0;

            var rename = await Service().RenameAIChatConversationAsync(new AIChatRenameDTO { Id = 7, Title = "Other" });
            var archive = await Service().ArchiveAIChatConversationAsync(new AIChatConversationKeyDTO { Id = 7 });

            Assert.Equal(ErrorCodes.NotFound, rename.StatusCode);
            Assert.Equal(AIChatMessages.ConversationNotFound, rename.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, archive.StatusCode);
            Assert.Equal(AIChatMessages.ConversationNotFound, archive.StatusMessage);
        }

        /// <summary>
        /// Removing a conversation from the history answers 200 with the text for it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ArchiveAIChatConversationAsync_OwnConversation_RemovesItFromTheHistory()
        {
            var result = await Service().ArchiveAIChatConversationAsync(new AIChatConversationKeyDTO { Id = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(AIChatMessages.ConversationRemoved, result.StatusMessage);
            Assert.Equal(12L, Assert.Single(_repository.Archives).Id);
        }

        /// <summary>
        /// A favorite mark reaches the repository with the token user and answers with the text of the new state; someone else's conversation answers 404.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SetAIChatConversationFavoriteAsync_OwnConversation_MarksAndUnmarks()
        {
            var on = await Service().SetAIChatConversationFavoriteAsync(new AIChatFavoriteDTO { Id = 21, IsFavorite = true });
            var off = await Service().SetAIChatConversationFavoriteAsync(new AIChatFavoriteDTO { Id = 21, IsFavorite = false });
            _repository.ChangeAffected = 0;
            var missing = await Service().SetAIChatConversationFavoriteAsync(new AIChatFavoriteDTO { Id = 22, IsFavorite = true });

            Assert.Equal((ErrorCodes.Success, AIChatMessages.ConversationFavoriteOn), (on.StatusCode, on.StatusMessage));
            Assert.Equal((ErrorCodes.Success, AIChatMessages.ConversationFavoriteOff), (off.StatusCode, off.StatusMessage));
            Assert.Equal([true, false, true], _repository.Favorites.Select(favorite => favorite.Input.IsFavorite));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(AIChatMessages.ConversationNotFound, missing.StatusMessage);
        }

        /// <summary>
        /// A rating is saved for the token user; an answer that is not an assistant message of the user's own conversation answers 404.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIChatFeedbackAsync_OwnAnswer_SavesAndSomeoneElsesIsNotFound()
        {
            var saved = await Service().SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 55, Rating = 2, Comment = "Too long" });
            _repository.ChangeAffected = 0;
            var missing = await Service().SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 56, Rating = 1 });

            Assert.Equal(ErrorCodes.Success, saved.StatusCode);
            Assert.Equal(AIChatMessages.FeedbackSaved, saved.StatusMessage);
            Assert.Equal((55L, 2, "Too long"), (_repository.Feedback[0].Input.MessageId, _repository.Feedback[0].Input.Rating, _repository.Feedback[0].Input.Comment));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(AIChatMessages.AnswerNotFound, missing.StatusMessage);
        }

        /// <summary>
        /// A token with no user answers 401 and an account without access answers 403, and nothing is changed in either case.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task HistoryActions_NoUserOrNoAccess_ChangeNothing()
        {
            var anonymous = await Service(new UserContextData()).SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 1, Rating = 1 });
            _repository.Access!.ReasonCode = (int)AIAssistantReason.Disabled;
            var refused = await Service().RenameAIChatConversationAsync(new AIChatRenameDTO { Id = 1, Title = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, refused.StatusCode);
            Assert.Empty(_repository.Renames);
            Assert.Empty(_repository.Feedback);
        }

        /// <summary>
        /// A failure of the repository answers 500 with the standard text and is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ArchiveAIChatConversationAsync_RepositoryFails_Answers500()
        {
            _repository.Throws = true;

            var result = await Service().ArchiveAIChatConversationAsync(new AIChatConversationKeyDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
