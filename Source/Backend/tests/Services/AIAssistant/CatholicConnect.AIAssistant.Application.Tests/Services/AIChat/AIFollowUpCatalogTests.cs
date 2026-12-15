namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIFollowUpCatalog"/>: the follow-up questions come from the closed list by what ran, only for tools the role may read, never the question just asked and never the tool that just ran, at most three, in
    /// the language of the chat; a how-to or page-finder answer and an unknown portal suggest nothing.
    /// </summary>
    public class AIFollowUpCatalogTests
    {
        private static readonly string[] _allDioceseTools = ["GetUpcomingEvents", "GetRecentAnnouncements", "GetBirthdays", "GetDioceseOverview", "GetBishopMessage"];

        private static IReadOnlyList<string> Get(string portal, string language, string[] ran, IReadOnlyCollection<string> offered, string? question = null)
        {
            return AIFollowUpCatalog.Get(new AIFollowUpRequest { Portal = portal, Language = language, Ran = ran, OfferedTools = offered, Question = question });
        }

        /// <summary>After the overview the best three are suggested in order, and the tool that ran is not among them.</summary>
        [Fact]
        public void Get_AfterOverview_SuggestsTheNextThree()
        {
            var result = Get(AIChatLimits.DiocesePortal, "en", ["GetDioceseOverview"], _allDioceseTools);

            Assert.Equal(["Show the upcoming events", "Show the recent announcements", "Show the birthdays this month"], result);
        }

        /// <summary>A tool the role may not read is never suggested; the next one takes its place.</summary>
        [Fact]
        public void Get_OnlyOfferedTools()
        {
            var result = Get(AIChatLimits.DiocesePortal, "en", ["GetDioceseOverview"], ["GetDioceseOverview", "GetBirthdays"]);

            Assert.Equal(["Show the birthdays this month"], result);
        }

        /// <summary>The question just asked is never suggested again, whatever its capitalisation or punctuation.</summary>
        [Fact]
        public void Get_NeverTheQuestionJustAsked()
        {
            var result = Get(AIChatLimits.DiocesePortal, "en", ["GetDioceseOverview"], _allDioceseTools, "show the upcoming events!");

            Assert.DoesNotContain("Show the upcoming events", result);
            Assert.Equal(2, result.Count);
        }

        /// <summary>The Spanish chat gets the Spanish questions.</summary>
        [Fact]
        public void Get_Spanish_GivesSpanishText()
        {
            var result = Get(AIChatLimits.ParishPortal, "es", ["GetParishOverview"], ["GetParishOverview", "GetFamilyStatistics", "GetMemberStatistics", "GetUpcomingEvents", "GetRecentAnnouncements", "GetMassSchedule"]);

            Assert.Equal(["Muestra las estadísticas de familias", "Muestra las estadísticas de miembros", "Muestra los próximos eventos"], result);
        }

        /// <summary>A how-to answer, a page-finder answer, an unknown tool and an unknown portal suggest nothing.</summary>
        [Fact]
        public void Get_NothingToSuggest_GivesEmpty()
        {
            Assert.Empty(Get(AIChatLimits.DiocesePortal, "en", [AIFollowUpCatalog.HowToTrigger], _allDioceseTools));
            Assert.Empty(Get(AIChatLimits.DiocesePortal, "en", [AIFollowUpCatalog.PageFinderTrigger], _allDioceseTools));
            Assert.Empty(Get(AIChatLimits.DiocesePortal, "en", ["UnknownTool"], _allDioceseTools));
            Assert.Empty(Get("other", "en", ["GetDioceseOverview"], _allDioceseTools));
        }

        /// <summary>Tools that already ran for the answer are not suggested, and the list is never longer than the limit.</summary>
        [Fact]
        public void Get_SkipsWhatRan_AndCapsTheList()
        {
            var result = Get(AIChatLimits.DiocesePortal, "en", ["GetDioceseOverview", "GetUpcomingEvents"], _allDioceseTools);

            Assert.DoesNotContain("Show the upcoming events", result);
            Assert.True(result.Count <= AIFollowUpCatalog.MaxFollowUps);
            Assert.NotEmpty(result);
        }

        /// <summary>Every tool code named in the catalog is a real tool of its portal, so a suggestion can be answered.</summary>
        [Fact]
        public void Catalog_OnlyNamesRealTools()
        {
            foreach (var (portal, questions) in AIFollowUpCatalog.Questions)
            {
                var codes = AIDataToolCatalog.ForPortal(portal).Select(tool => tool.Code).ToList();
                foreach (string code in questions.Keys)
                {
                    Assert.Contains(code, codes);
                }
            }
        }
    }
}
