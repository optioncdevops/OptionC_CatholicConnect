namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIChat
{
    /// <summary>
    /// Tests for the history and feedback actions of <see cref="AIChatController"/>: rename, remove from the history and rate an answer. Each is a POST with its action name and the chat rate limit, calls the
    /// service once with the bound input and maps the status of the answer to the HTTP answer.
    /// </summary>
    public class AIChatHistoryControllerTests
    {
        private readonly FakeAIChatService _service = new();

        private AIChatController Controller()
        {
            return new AIChatController(_service, new FakeAIActionService()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The three actions are POST, carry their action name and are rate limited like the other chat writes.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbNamesAndRateLimit()
        {
            foreach ((string method, string name) in new[] { (nameof(AIChatController.RenameAIChatConversation), "RenameAIChatConversation"), (nameof(AIChatController.SetAIChatConversationFavorite), "SetAIChatConversationFavorite"), (nameof(AIChatController.ArchiveAIChatConversation), "ArchiveAIChatConversation"), (nameof(AIChatController.SaveAIChatFeedback), "SaveAIChatFeedback") })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIChatController), method));
                Assert.Equal(name, ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), method)[0].Name);
                Assert.Single(ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(AIChatController), method));
            }
        }

        /// <summary>
        /// Each action passes the bound input to the service once and maps the service status to the HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task HistoryActions_PassTheInputAndMapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var rename = new AIChatRenameDTO { Id = 4, Title = "Picnic" };
            var key = new AIChatConversationKeyDTO { Id = 4 };
            var feedback = new AIChatFeedbackDTO { MessageId = 9, Rating = 1 };

            var renamed = await Controller().RenameAIChatConversation(rename);
            var archived = await Controller().ArchiveAIChatConversation(key);
            var rated = await Controller().SaveAIChatFeedback(feedback);
            var starred = await Controller().SetAIChatConversationFavorite(new AIChatFavoriteDTO { Id = 4, IsFavorite = true });

            Assert.All([renamed, archived, rated, starred], result => Assert.Equal(expected, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IAIChatService.RenameAIChatConversationAsync), nameof(IAIChatService.ArchiveAIChatConversationAsync), nameof(IAIChatService.SaveAIChatFeedbackAsync), nameof(IAIChatService.SetAIChatConversationFavoriteAsync)], _service.Calls);
            Assert.True(Assert.IsType<AIChatFavoriteDTO>(_service.LastArgument).IsFavorite);
        }
    }
}
