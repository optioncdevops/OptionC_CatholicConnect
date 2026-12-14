namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the pasted-table answer inside <see cref="AIChatService"/>: a table of parishes with a request to add them is answered with the fixed text and one add-form card for each row (values and empty fields on the
    /// card), stored with the answer, with no model call, no FAQ lookup and no usage row; with no add page for the role, or a message that is no table, the chat goes on as before.
    /// </summary>
    public class AIChatServicePrefillTests
    {
        private const string Table = "Id\tName\tPatron\tCity\tState\nPH-1\tSt Mary\t\tDayton\tOhio\nPH-2\tSt John\tJohn\tToledo\tOhio\n\ncan you create these two parish";

        private static readonly AINavigationCardResult _addCard = new() { Pages = [new AINavigationPageResult { Title = "Add Parish", Path = ["Main Menu", "Diocese", "Parish"], Route = "/add-parish" }] };

        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _model = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly FakeDataToolService _tools = new();
        private readonly FakeActionService _actions = new();
        private readonly FakeNavigationService _navigation = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        /// <summary>Starts every test with the access answer of a Diocese portal account (no parish).</summary>
        public AIChatServicePrefillTests()
        {
            _repository.Access!.AccountParishId = null;
        }

        private AIChatService Service()
        {
            return new AIChatService(_repository, _calls, _model, _faq, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting()), _tools, new FakeDataAnswerService(), _actions, _navigation, _logger);
        }

        private static AIChatMessageDTO Message(string text = Table)
        {
            return new AIChatMessageDTO { Message = text, RoutePath = "/dashboard" };
        }

        /// <summary>The table is the whole answer: the fixed text and one card page for each row travel in the reply, the add page is asked for with the add right, and nothing else runs.</summary>
        [Fact]
        public async Task Send_TableOfParishes_AnswersOneCardPerRowAndCallsNothingElse()
        {
            _navigation.Card = _addCard;

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.Equal(AIChatMessages.PrefillReadyEn, reply.Reply);
            Assert.Equal(2, reply.Navigation!.Pages.Count);
            Assert.Equal("St Mary", reply.Navigation.Pages[0].Prefill!.Subject);
            Assert.Equal("Toledo", reply.Navigation.Pages[1].Prefill!.Values["city"]);
            Assert.Contains("Patron", reply.Navigation.Pages[0].Prefill!.Missing);
            Assert.Equal(["/add-parish"], Assert.Single(_navigation.RouteRequests));
            Assert.Equal([true], _navigation.AddPageRequests);
            Assert.Empty(_model.Requests);
            Assert.Empty(_faq.Lookups);
            Assert.Empty(_calls.Usage);
        }

        /// <summary>The answer is stored with its cards (a refresh shows them again) and the stored prefill reads back.</summary>
        [Fact]
        public async Task Send_TableOfParishes_StoresTheCardsWithTheAnswer()
        {
            _navigation.Card = _addCard;

            await Service().SendAIChatMessageAsync(Message());

            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole], _repository.Stored.Select(item => item.Role));
            var stored = new AIChatMessageResult { Role = AIChatLimits.AssistantRole, ExtrasJson = _repository.Stored[1].ExtrasJson };
            AIChatExtras.Apply(stored);
            Assert.Equal("St John", stored.Navigation!.Pages[1].Prefill!.Subject);
            Assert.Equal("Toledo", stored.Navigation.Pages[1].Prefill!.Values["city"]);
        }

        /// <summary>A Spanish account gets the Spanish text.</summary>
        [Fact]
        public async Task Send_TableOfParishes_AnswersInTheLanguageOfTheUser()
        {
            _navigation.Card = _addCard;
            _repository.Access!.UserLanguage = AIChatMessages.Spanish;

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message(Table.Replace("create these two parish", "crear estas parroquias", StringComparison.Ordinal)))).ResultData);

            Assert.Equal(AIChatMessages.PrefillReadyEs, reply.Reply);
            Assert.Contains("Contraseña Del Administrador", reply.Navigation!.Pages[0].Prefill!.Missing);
        }

        /// <summary>A role with no add right for the page gets no card (the navigation service leaves the add page out), so the chat goes on as before and the model answers.</summary>
        [Fact]
        public async Task Send_NoAddPageForTheRole_FallsThroughToTheOrdinaryChat()
        {
            _navigation.Card = null;

            var result = await Service().SendAIChatMessageAsync(Message());

            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.NotEqual(AIChatMessages.PrefillReadyEn, reply.Reply);
            Assert.Single(_navigation.RouteRequests);
        }

        /// <summary>A message that is no table never asks the navigation service for the add page.</summary>
        [Fact]
        public async Task Send_NoTable_DoesNotLookForTheAddPage()
        {
            _navigation.Card = _addCard;

            await Service().SendAIChatMessageAsync(Message("can you create these two parish"));

            Assert.DoesNotContain(_navigation.RouteRequests, routes => routes.Contains("/add-parish"));
        }
    }
}
