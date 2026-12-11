namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the how-to answer inside <see cref="AIChatService"/>: "How do I add a vicariate?" is answered with the fixed steps, the choice that fills the form here and the card of the LIST page, stored with the message, with
    /// no model call, no FAQ lookup and no usage row; it runs after the access notice and the page finder and before the FAQ; with no offer (no right, no single action), no page or no button the chat goes on as before.
    /// </summary>
    public class AIChatServiceHowToTests
    {
        private const string Question = "How do I add a vicariate?";

        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _model = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly FakeDataToolService _tools = new();
        private readonly FakeActionService _actions = new();
        private readonly FakeNavigationService _navigation = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        /// <summary>Starts every test with a Diocese portal account (no parish).</summary>
        public AIChatServiceHowToTests()
        {
            _repository.Access!.AccountParishId = null;
        }

        private AIChatService Service()
        {
            return new AIChatService(_repository, _calls, _model, _faq, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting()), _tools, new FakeDataAnswerService(), _actions, _navigation, _logger);
        }

        private static AIHowToOffer Offer(string message = Question, bool formAvailable = true)
        {
            return new AIHowToOffer { Target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, message)!, FormAvailable = formAvailable };
        }

        private static AINavigationCardResult DeaneryCard()
        {
            return new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Deanery", Path = ["Diocese", "Deanery"], Route = "/deaneries", Links = [new AINavigationLinkResult { Label = "Add Vicariate", Route = "/add-vicariate" }] }] };
        }

        private static AIChatMessageDTO Message(string text = Question)
        {
            return new AIChatMessageDTO { Message = text, RoutePath = "/dashboard" };
        }

        /// <summary>The how-to answer is the whole reply: the steps, one choice that opens the form and the list-page card with no button; nothing else runs (no FAQ, no model, no usage row).</summary>
        [Fact]
        public async Task Send_HowTo_AnswersStepsChoiceAndListCard()
        {
            _actions.HowToOffer = Offer();
            _navigation.FoundCard = DeaneryCard();

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.Contains("1. Open **Main Menu > Diocese > Deanery**.", reply.Reply, StringComparison.Ordinal);
            Assert.Contains("2. Click **Add Vicariate**.", reply.Reply, StringComparison.Ordinal);
            Assert.Contains("**Vicariate Name**", reply.Reply, StringComparison.Ordinal);
            Assert.Contains("4. Click **Save**.", reply.Reply, StringComparison.Ordinal);
            var option = Assert.Single(Assert.IsType<AIChoiceSetResult>(reply.Choices).Options);
            Assert.Equal("AddVicariate", AIAccessNotice.FindFormAction(AIChatLimits.DiocesePortal, option.Label)?.Code);
            var page = Assert.Single(Assert.IsType<AINavigationCardResult>(reply.Navigation).Pages);
            Assert.Equal("/deaneries", page.Route);
            Assert.Empty(page.Links);
            Assert.Empty(reply.FollowUps);
            Assert.False(reply.IsFromFaq);
            Assert.False(reply.IsRefused);
            Assert.Equal(_repository.StartedId, reply.ConversationId);
            Assert.Equal([true], _navigation.FinderAddPageRequests);
            Assert.Empty(_model.Requests);
            Assert.Empty(_faq.Lookups);
            Assert.Empty(_calls.Usage);
        }

        /// <summary>The user message and the answer are stored, the answer with its choice and the list-page card (so a refresh shows the card again), like the page finder answer.</summary>
        [Fact]
        public async Task Send_HowTo_StoresTheAnswerWithTheChoiceAndTheCard()
        {
            _actions.HowToOffer = Offer();
            _navigation.FoundCard = DeaneryCard();

            await Service().SendAIChatMessageAsync(Message());

            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole], _repository.Stored.Select(item => item.Role));
            Assert.Equal(Question, _repository.Stored[0].Content);
            Assert.StartsWith("Here are the steps for **New Vicariate**:", _repository.Stored[1].Content, StringComparison.Ordinal);
            Assert.Contains("Fill The Form Here", _repository.Stored[1].ChoicesJson, StringComparison.Ordinal);
            var stored = new AIChatMessageResult { Role = AIChatLimits.AssistantRole, ExtrasJson = _repository.Stored[1].ExtrasJson };
            AIChatExtras.Apply(stored);
            Assert.Equal("/deaneries", Assert.Single(Assert.IsType<AINavigationCardResult>(stored.Navigation).Pages).Route);
        }

        /// <summary>The page is looked for with the page title, then with the nouns, until a card gives the button: here the second term set finds the page.</summary>
        [Fact]
        public async Task Send_HowTo_TriesTheNextTermSet()
        {
            _actions.HowToOffer = Offer();
            _navigation.FoundCards.Enqueue(null);
            _navigation.FoundCards.Enqueue(DeaneryCard());

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.Equal(["vicariate", "deanery"], _navigation.FinderRequests.Select(terms => string.Join(' ', terms)));
            Assert.Equal("/deaneries", Assert.Single(reply.Navigation!.Pages).Route);
        }

        /// <summary>A change question gets the row menu steps and the list page, with no choice, and the page is read without add buttons.</summary>
        [Fact]
        public async Task Send_HowToEdit_AnswersTheRowMenuSteps()
        {
            _actions.HowToOffer = Offer("How do I edit a vicariate?");
            _navigation.FoundCard = DeaneryCard();

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("How do I edit a vicariate?"))).ResultData);

            Assert.Contains("3. Open the row menu of the record and choose **Edit**.", reply.Reply, StringComparison.Ordinal);
            Assert.Null(reply.Choices);
            Assert.Equal([false], _navigation.FinderAddPageRequests);
        }

        /// <summary>A Spanish account gets the Spanish steps.</summary>
        [Fact]
        public async Task Send_HowTo_SpanishAccount_GetsSpanishSteps()
        {
            _repository.Access!.UserLanguage = AIChatMessages.Spanish;
            _actions.HowToOffer = Offer("Como agrego un vicariato");
            _navigation.FoundCard = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Decanato", Path = ["Diócesis", "Decanato"], Route = "/deaneries", Links = [new AINavigationLinkResult { Label = "Agregar Vicariato", Route = "/add-vicariate" }] }] };

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("Como agrego un vicariato"))).ResultData);

            Assert.Contains("1. Abra **Menú Principal > Diócesis > Decanato**.", reply.Reply, StringComparison.Ordinal);
            Assert.Equal("es", reply.Language);
        }

        /// <summary>The access notice comes first: a role with no right gets the notice and the how-to is never asked.</summary>
        [Fact]
        public async Task Send_AccessNotice_RunsBeforeTheHowTo()
        {
            _actions.AccessNotice = "You do not have permission.";
            _actions.HowToOffer = Offer();
            _navigation.FoundCard = DeaneryCard();

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.True(reply.IsAccessDenied);
            Assert.Empty(_actions.HowToRequests);
            Assert.Empty(_navigation.FinderRequests);
        }

        /// <summary>With no offer (the role has no right, or the question names no single action) the chat goes on to the FAQ and the model, and no page is looked for.</summary>
        [Fact]
        public async Task Send_NoOffer_FallsThroughToTheOrdinaryChat()
        {
            _actions.HowToOffer = null;

            await Service().SendAIChatMessageAsync(Message());

            Assert.Equal([Question], _actions.HowToRequests);
            Assert.Empty(_navigation.FinderRequests);
            Assert.Single(_faq.Lookups);
            Assert.Single(_model.Requests);
        }

        /// <summary>A page or a button that cannot be named (no card, or no add button) goes on to the FAQ and the model as before.</summary>
        [Fact]
        public async Task Send_NoPageOrNoButton_FallsThroughToTheOrdinaryChat()
        {
            _actions.HowToOffer = Offer();
            _navigation.FoundCard = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Deanery", Path = ["Diocese", "Deanery"], Route = "/deaneries" }] };

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.DoesNotContain("Here are the steps", reply.Reply, StringComparison.Ordinal);
            Assert.True(_navigation.FinderRequests.Count >= 1);
            Assert.Single(_faq.Lookups);
            Assert.Single(_model.Requests);
        }

        /// <summary>The form choice is left out when the in-chat form is not available (the actions are off): the steps are still given.</summary>
        [Fact]
        public async Task Send_FormNotAvailable_HasNoChoice()
        {
            _actions.HowToOffer = Offer(formAvailable: false);
            _navigation.FoundCard = DeaneryCard();

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.Null(reply.Choices);
            Assert.DoesNotContain("Fill The Form Here", reply.Reply, StringComparison.Ordinal);
            Assert.Null(_repository.Stored[1].ChoicesJson);
        }
    }
}
