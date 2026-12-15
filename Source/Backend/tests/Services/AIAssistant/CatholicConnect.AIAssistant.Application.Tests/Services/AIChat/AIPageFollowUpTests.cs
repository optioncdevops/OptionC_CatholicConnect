namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIFollowUpCatalog.GetForPages"/>: an ordinary answer (no data tool) suggests what the user can do on the pages of the card, the overview of the system on the first message, never the
    /// question just asked, never a name that is too long, in the language of the chat and at most three.
    /// </summary>
    public class AIPageFollowUpTests
    {
        private static IReadOnlyList<string> Get(string language, string[] titles, string? question = null, bool first = false)
        {
            return AIFollowUpCatalog.GetForPages(new AIPageFollowUpRequest { Language = language, PageTitles = titles, Question = question, IsFirstTurn = first });
        }

        /// <summary>
        /// The two first pages of the card each get a question and the first message adds the overview, in the order of the card, at most three.
        /// </summary>
        [Fact]
        public void GetForPages_CardPagesAndFirstTurn_SuggestsPagesThenOverview()
        {
            var questions = Get("en", ["Parish", "Families", "Staff"], first: true);

            Assert.Equal(["What can I do on the Parish page?", "What can I do on the Families page?", "Give me an overview of the system"], questions);
        }

        /// <summary>
        /// The Spanish chat gets Spanish questions.
        /// </summary>
        [Fact]
        public void GetForPages_Spanish_SuggestsInSpanish()
        {
            Assert.Equal(["¿Qué puedo hacer en la página Parroquias?", "Dame un resumen del sistema"], Get("es", ["Parroquias"], first: true));
        }

        /// <summary>
        /// An answer with no card suggests the current page question (and the overview on the first message); the question just asked is never repeated; a very long page name is skipped.
        /// </summary>
        [Fact]
        public void GetForPages_NoCardAskedOrLongName_AreHandled()
        {
            Assert.Equal(["What can I do on this page?"], Get("en", []));
            Assert.Equal(["Give me an overview of the system"], Get("en", [], question: "What can I do on this page?", first: true));
            Assert.Empty(Get("en", [new string('x', AIFollowUpCatalog.MaxTitleCharacters + 1)], question: "anything"));
        }

        /// <summary>
        /// Each suggestion is either a page question the model answers from the page help or the overview question the portal map answers: the overview wording is an overview request, the page wording is not.
        /// </summary>
        [Fact]
        public void GetForPages_Suggestions_AreUnderstoodByTheChat()
        {
            Assert.True(AIPageFinder.IsOverviewRequest("Give me an overview of the system"));
            Assert.True(AIPageFinder.IsOverviewRequest("Dame un resumen del sistema"));
            Assert.False(AIPageFinder.IsOverviewRequest("What can I do on the Parish page?"));
            Assert.False(AIPageFinder.IsOverviewRequest("¿Qué puedo hacer en la página Parroquias?"));
        }

        /// <summary>
        /// The two statistics tools have a question for the "after" lists of the Parish portal.
        /// </summary>
        [Fact]
        public void Questions_ParishStatisticsTools_HaveSuggestions()
        {
            var questions = AIFollowUpCatalog.Questions[AIChatLimits.ParishPortal];

            Assert.Equal("Show the family statistics", questions["GetFamilyStatistics"].English);
            Assert.Equal("Muestra las estadísticas de miembros", questions["GetMemberStatistics"].Spanish);
        }
    }
}
