namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the navigation card inside <see cref="AIChatService"/>: it is asked for the reply the user will see, on the FAQ path and the model path, and only for an answer (never for a refusal, an approval card or the access
    /// notice); with no card the reply is exactly as before.
    /// </summary>
    public class AIChatServiceNavigationTests
    {
        private static readonly AINavigationCardResult _card = new() { Pages = [new AINavigationPageResult { Title = "Commissions", Path = ["Group Ministries", "Commissions"], Route = "/commissions" }] };

        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _model = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly FakeDataToolService _tools = new();
        private readonly FakeActionService _actions = new();
        private readonly FakeNavigationService _navigation = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        /// <summary>Starts every test with the access answer of a Diocese portal account (no parish).</summary>
        public AIChatServiceNavigationTests()
        {
            _repository.Access!.AccountParishId = null;
        }

        private AIChatService Service()
        {
            return new AIChatService(_repository, _calls, _model, _faq, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting()), _tools, new FakeDataAnswerService(), _actions, _navigation, _logger);
        }

        private static AIChatMessageDTO Message()
        {
            return new AIChatMessageDTO { Message = "Where are the commissions?", RoutePath = "/families" };
        }

        /// <summary>A model answer gets the card, built from the reply text the user sees.</summary>
        [Fact]
        public async Task Send_ModelAnswer_CarriesTheCard()
        {
            _navigation.Card = _card;

            var result = await Service().SendAIChatMessageAsync(Message());

            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.Same(_card, reply.Navigation);
            Assert.Equal(["To add a family open /families and choose Add."], _navigation.Replies);
        }

        /// <summary>A FAQ answer gets the card too (its text names routes the same way).</summary>
        [Fact]
        public async Task Send_FaqAnswer_CarriesTheCard()
        {
            _faq.Answer = new AIFaqChatAnswer { FaqId = 3, AnswerText = "Open /commissions.", SavedTokens = 100 };
            _navigation.Card = _card;

            var result = await Service().SendAIChatMessageAsync(Message());

            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.True(reply.IsFromFaq);
            Assert.Same(_card, reply.Navigation);
            Assert.Equal(["Open /commissions."], _navigation.Replies);
        }

        /// <summary>A question that does not ask for a change asks for list pages only, on the model path and the FAQ path.</summary>
        [Fact]
        public async Task Send_NoChangeAsked_AsksForListPagesOnly()
        {
            _navigation.Card = _card;
            await Service().SendAIChatMessageAsync(Message());
            _faq.Answer = new AIFaqChatAnswer { FaqId = 3, AnswerText = "Open /commissions.", SavedTokens = 100 };
            await Service().SendAIChatMessageAsync(Message());

            Assert.Equal([false, false], _navigation.AddPageRequests);
        }

        /// <summary>A message that asks to add something asks for the add pages too, on the model path and the FAQ path.</summary>
        [Fact]
        public async Task Send_ChangeAsked_AsksForAddPages()
        {
            var message = new AIChatMessageDTO { Message = "Where can I add a commission?", RoutePath = "/families" };
            _navigation.Card = _card;
            await Service().SendAIChatMessageAsync(message);
            _faq.Answer = new AIFaqChatAnswer { FaqId = 3, AnswerText = "Open /commissions.", SavedTokens = 100 };
            await Service().SendAIChatMessageAsync(message);

            Assert.Equal([true, true], _navigation.AddPageRequests);
        }

        /// <summary>With no card the reply has none and nothing else changes.</summary>
        [Fact]
        public async Task Send_NoCard_ReplyHasNone()
        {
            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.Null(reply.Navigation);
            Assert.False(string.IsNullOrWhiteSpace(reply.Reply));
        }

        /// <summary>The access notice is a warning, not a guide: it is never given a card, and the card is not even asked for.</summary>
        [Fact]
        public async Task Send_AccessNotice_HasNoCard()
        {
            _actions.AccessNotice = "You do not have permission.";
            _navigation.Card = _card;

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.True(reply.IsAccessDenied);
            Assert.Null(reply.Navigation);
            Assert.Empty(_navigation.Replies);
        }
    }
}
