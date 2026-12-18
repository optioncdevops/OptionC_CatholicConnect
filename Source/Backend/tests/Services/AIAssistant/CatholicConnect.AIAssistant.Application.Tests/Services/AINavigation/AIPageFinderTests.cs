namespace CatholicConnect.AIAssistant.Application.Tests.Services.AINavigation
{
    /// <summary>
    /// Tests for <see cref="AIPageFinder"/>: which messages are find requests (and which are not: data questions, how-to questions, changes, long messages), the search terms taken from a message, and the ranking of
    /// the Published pages (every term must name the page, the exact title first, an unavailable page never, at most three routes, no route twice).
    /// </summary>
    public class AIPageFinderTests
    {
        private static AIChatFinderPageResult Page(string route, string titleEn, string titleEs, string? parentEn = null, string? parentEs = null, string? purpose = null)
        {
            return new AIChatFinderPageResult { RoutePath = route, TitleEn = titleEn, TitleEs = titleEs, ParentTitleEn = parentEn, ParentTitleEs = parentEs, PurposeEn = purpose };
        }

        private static List<AIChatFinderPageResult> DiocesePages()
        {
            return
            [
                Page("/announcements", "Announcements", "Anuncios", "Dashboard", "Panel Principal", "The announcements of the diocese."),
                Page("/pastor-transfer", "Transfer", "Traslado", "Directory", "Directorio", "The transfer of a pastor."),
                Page("/reports/pastor-transfer", "Pastor Transfer", "Traslado De Párrocos", "General Reports", "Informes Generales", "The pastor transfer report."),
                Page("/parishes", "Parish", "Parroquias", null, null, "The parishes of the diocese."),
                Page("/parish-profile", "Parish Profile", "Perfil De La Parroquia", "Parish", "Parroquias", "The profile of a parish."),
                Page("/vicariates", "Vicariates", "Vicariatos", null, null, "The vicariates."),
                Page("/religious-men-congregations", "Religious Men Congregations", "Congregaciones Religiosas Masculinas", "Religious Congregations", "Congregaciones Religiosas", "The congregations."),
                Page("/institute", "Institute", "Instituto", "Directory", "Directorio", "The Institute menu entry, which is not built yet: the page only shows Coming Soon."),
                Page("/parish-calendar", "Parish Calendar", "Calendario Parroquial", null, null, "The Parish Calendar menu entry has no screen of its own in the portal yet."),
                Page("/reports/hidden", "Hidden Transfer Report", "Informe Oculto", null, null, "This page is listed in the menu but is not available in the portal yet: it has no screen, form or action.")
            ];
        }

        /// <summary>The two messages of the owner, the other find requests of English and Spanish, and the "where is" questions are find requests.</summary>
        [Theory]
        [InlineData("can you find and give me the transfer page")]
        [InlineData("can you find the Pastor Transfer page")]
        [InlineData("Where is the transfer page?")]
        [InlineData("open the announcements page")]
        [InlineData("take me to the parishes screen")]
        [InlineData("give me the link to the vicariates")]
        [InlineData("where is the pastor transfer")]
        [InlineData("where do I find the reports")]
        [InlineData("where can I see the parish profile")]
        [InlineData("go to the vicariates menu")]
        [InlineData("necesito la pagina de traslado")]
        [InlineData("abrir la pantalla de anuncios")]
        [InlineData("dame el enlace de las parroquias")]
        [InlineData("¿Dónde está la página de vicariatos?")]
        [InlineData("donde esta el traslado")]
        [InlineData("llevame a la pagina de parroquias")]
        public void IsFindRequest_AskForAPage_IsTrue(string message)
        {
            Assert.True(AIPageFinder.IsFindRequest(message));
        }

        /// <summary>A data question, a how-to question, a change, an empty or a long message is not a find request.</summary>
        [Theory]
        [InlineData("show me the announcements")]
        [InlineData("how many parishes")]
        [InlineData("how do I add a parish")]
        [InlineData("add a new announcement")]
        [InlineData("create the announcements page")]
        [InlineData("open the page and delete the announcement")]
        [InlineData("update the pastor transfer page")]
        [InlineData("what is a vicariate")]
        [InlineData("who is the bishop")]
        [InlineData("where is my parish located on the map of the whole diocese today please")]
        [InlineData("muestrame las parroquias")]
        [InlineData("cuantas parroquias hay")]
        [InlineData("agregar un anuncio")]
        [InlineData("find")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void IsFindRequest_OtherMessages_IsFalse(string? message)
        {
            Assert.False(AIPageFinder.IsFindRequest(message));
        }

        /// <summary>A message of more than twelve words is never a find request, even with a locate word and a page word.</summary>
        [Fact]
        public void IsFindRequest_LongMessage_IsFalse()
        {
            Assert.True(AIPageFinder.IsFindRequest("find the transfer page"));
            Assert.False(AIPageFinder.IsFindRequest("please find the transfer page for me because I would like to read about the pastor and the parish"));
            Assert.True(AIPageFinder.IsFindRequest(string.Join(' ', Enumerable.Repeat("find", AINavigationLimits.FinderMaxWords - 1)) + " page"));
            Assert.False(AIPageFinder.IsFindRequest(string.Join(' ', Enumerable.Repeat("find", AINavigationLimits.FinderMaxWords)) + " page"));
        }

        /// <summary>The terms drop the stop, locate and page words, are lower case, singular, each once and at most five.</summary>
        [Theory]
        [InlineData("can you find and give me the transfer page", "transfer")]
        [InlineData("can you find the Pastor Transfer page", "pastor|transfer")]
        [InlineData("take me to the parishes screen", "parish")]
        [InlineData("where is the pastor transfer", "pastor|transfer")]
        [InlineData("open the Ministries page", "ministry")]
        [InlineData("give me the link to the announcements", "announcement")]
        [InlineData("necesito la pagina de traslado", "traslado")]
        [InlineData("¿Dónde está la página de congregaciones?", "congregacion")]
        [InlineData("find the transfer transfers page", "transfer")]
        [InlineData("find page the", "")]
        public void ExtractTerms_TakesTheWordsThatNameAPage(string message, string expected)
        {
            ArgumentNullException.ThrowIfNull(expected);
            string[] terms = [.. AIPageFinder.ExtractTerms(message)];

            Assert.Equal(expected.Length == 0 ? [] : expected.Split('|'), terms);
        }

        /// <summary>
        /// The menu report "Parish Details" (route /reports/directory, parent General Reports) is found by "How do I open the Parish Details report?": the report word stays a term and is a word of the parent and the route, and
        /// the Parish page, which has no "detail" word, is not on the card.
        /// </summary>
        [Fact]
        public void Rank_ParishDetailsReport_IsTheDirectoryReport()
        {
            var pages = DiocesePages();
            pages.Add(Page("/reports/directory", "Parish Details", "Detalles De La Parroquia", "General Reports", "Informes Generales", "The parish directory report."));
            var terms = AIPageFinder.ExtractTerms("How do I open the Parish Details report?");

            Assert.Equal(["parish", "detail", "report"], terms);
            Assert.Equal(["/reports/directory"], AIPageFinder.Rank(pages, terms, "en"));
        }

        /// <summary>At most five terms are taken, in the order of the message; a null or blank message gives none.</summary>
        [Fact]
        public void ExtractTerms_AtMostFive_AndNoneForBlank()
        {
            var terms = AIPageFinder.ExtractTerms("find alpha beta gamma delta epsilon zeta page");

            Assert.Equal(["alpha", "beta", "gamma", "delta", "epsilon"], terms);
            Assert.Empty(AIPageFinder.ExtractTerms(null));
            Assert.Empty(AIPageFinder.ExtractTerms("  "));
        }

        /// <summary>The plural rules of English and Spanish give the singular, and short words and words ending in ss, us or is stay.</summary>
        [Theory]
        [InlineData("parishes", "parish")]
        [InlineData("ministries", "ministry")]
        [InlineData("reports", "report")]
        [InlineData("churches", "church")]
        [InlineData("classes", "class")]
        [InlineData("congregaciones", "congregacion")]
        [InlineData("parroquias", "parroquia")]
        [InlineData("address", "address")]
        [InlineData("status", "status")]
        [InlineData("diocesis", "diocesis")]
        [InlineData("bus", "bus")]
        [InlineData("transfer", "transfer")]
        public void ToSingular_RulesOfThePlural(string word, string expected)
        {
            Assert.Equal(expected, AIPageFinder.ToSingular(word));
        }

        /// <summary>Two words are the same word when one is a plural form of the other; different words are not.</summary>
        [Theory]
        [InlineData("parish", "parishes", true)]
        [InlineData("parishes", "parish", true)]
        [InlineData("male", "males", true)]
        [InlineData("ministry", "ministries", true)]
        [InlineData("congregacion", "congregaciones", true)]
        [InlineData("report", "reports", true)]
        [InlineData("report", "repo", false)]
        [InlineData("parish", "priest", false)]
        public void IsSameWord_PluralForms(string first, string second, bool expected)
        {
            Assert.Equal(expected, AIPageFinder.IsSameWord(first, second));
        }

        /// <summary>"transfer" returns both Diocese pages, the page whose title is exactly "Transfer" first; the page that is not built yet is never returned.</summary>
        [Fact]
        public void Rank_Transfer_ReturnsBothPages_ExactTitleFirst()
        {
            var routes = AIPageFinder.Rank(DiocesePages(), ["transfer"], "en");

            Assert.Equal(["/pastor-transfer", "/reports/pastor-transfer"], routes);
        }

        /// <summary>"pastor transfer" returns the report page (the exact title) first and the Transfer page (the word "pastor" is in its route) second.</summary>
        [Fact]
        public void Rank_PastorTransfer_ReturnsTheReportThenTheTransferPage()
        {
            var routes = AIPageFinder.Rank(DiocesePages(), ["pastor", "transfer"], "en");

            Assert.Equal(["/reports/pastor-transfer", "/pastor-transfer"], routes);
        }

        /// <summary>A page whose purpose says it is not built yet, has no screen, or is not available in the portal yet is never returned, however well its title matches.</summary>
        [Theory]
        [InlineData("institute")]
        [InlineData("calendar")]
        [InlineData("hidden")]
        public void Rank_UnavailablePage_IsNeverReturned(string term)
        {
            Assert.Empty(AIPageFinder.Rank(DiocesePages(), [term], "en"));
        }

        /// <summary>The availability check reads the three marks the knowledge extractor writes, without case, and a missing purpose is available.</summary>
        [Theory]
        [InlineData("It is NOT AVAILABLE IN THE PORTAL YET.", false)]
        [InlineData("The Institute menu entry, which is not built yet: the page only shows Coming Soon.", false)]
        [InlineData("The Parish Calendar menu entry has no screen of its own in the portal yet.", false)]
        [InlineData("The transfer of a pastor.", true)]
        [InlineData(null, true)]
        [InlineData("", true)]
        public void IsAvailable_ReadsThePurposeText(string? purpose, bool expected)
        {
            Assert.Equal(expected, AIPageFinder.IsAvailable(Page("/x", "X", "X", purpose: purpose)));
        }

        /// <summary>A page with no route is not available.</summary>
        [Fact]
        public void IsAvailable_NoRoute_IsFalse()
        {
            Assert.False(AIPageFinder.IsAvailable(Page(" ", "X", "X")));
        }

        /// <summary>Every term must name the page: a word that is in no title, route or parent gives no route, and an unknown word returns none.</summary>
        [Fact]
        public void Rank_UnknownWordOrExtraUnknownTerm_ReturnsNone()
        {
            Assert.Empty(AIPageFinder.Rank(DiocesePages(), ["zebra"], "en"));
            Assert.Empty(AIPageFinder.Rank(DiocesePages(), ["transfer", "zebra"], "en"));
            Assert.Empty(AIPageFinder.Rank(DiocesePages(), [], "en"));
        }

        /// <summary>A term that is only in the route or the parent is not enough: at least one term must be in a title.</summary>
        [Fact]
        public void Rank_TermsOnlyInRouteOrParent_ReturnsNone()
        {
            var pages = new List<AIChatFinderPageResult> { Page("/pastor-transfer", "Transfer", "Traslado", "Directory", "Directorio") };

            Assert.Empty(AIPageFinder.Rank(pages, ["directory"], "en"));
            Assert.Empty(AIPageFinder.Rank(pages, ["pastor"], "en"));
            Assert.Equal(["/pastor-transfer"], AIPageFinder.Rank(pages, ["directory", "transfer"], "en"));
        }

        /// <summary>A Spanish term finds the page by its Spanish title, and the English one by its English title, in either chat language.</summary>
        [Theory]
        [InlineData("traslado", "es")]
        [InlineData("traslado", "en")]
        [InlineData("transfer", "es")]
        public void Rank_BothLanguages_FindThePage(string term, string language)
        {
            Assert.Contains("/pastor-transfer", AIPageFinder.Rank(DiocesePages(), [term], language));
        }

        /// <summary>A plural term finds the singular title and the other way round.</summary>
        [Fact]
        public void Rank_PluralAndSingular_Match()
        {
            Assert.Equal(["/parishes", "/parish-profile"], AIPageFinder.Rank(DiocesePages(), ["parish"], "en"));
            Assert.Equal(["/vicariates"], AIPageFinder.Rank(DiocesePages(), ["vicariate"], "en"));
            Assert.Equal(["/religious-men-congregations"], AIPageFinder.Rank(DiocesePages(), ["congregation"], "en"));
        }

        /// <summary>At most three routes are returned, best first, and a route that is in the list twice is returned once.</summary>
        [Fact]
        public void Rank_AtMostThree_AndNoRouteTwice()
        {
            var pages = new List<AIChatFinderPageResult>
            {
                Page("/a-report", "Report A", "Informe A"),
                Page("/b-report", "Report B", "Informe B"),
                Page("/report", "Report", "Informe"),
                Page("/c-report", "Report C", "Informe C"),
                Page("/report", "Report", "Informe"),
                Page("/REPORT", "Report", "Informe")
            };

            var routes = AIPageFinder.Rank(pages, ["report"], "en");

            Assert.Equal(3, routes.Count);
            Assert.Equal("/report", routes[0], ignoreCase: true);
            Assert.Equal(routes.Count, routes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        /// <summary>The order is the same every time: terms in the title, exact title, fewer extra words, shorter route, then the route text.</summary>
        [Fact]
        public void Rank_Order_IsDeterministic()
        {
            var pages = new List<AIChatFinderPageResult>
            {
                Page("/zz-news", "News", "Noticias"),
                Page("/aa-news", "News", "Noticias"),
                Page("/news-long-route-here", "News", "Noticias")
            };

            Assert.Equal(["/aa-news", "/zz-news", "/news-long-route-here"], AIPageFinder.Rank(pages, ["news"], "en"));
            Assert.Equal(["/aa-news", "/zz-news", "/news-long-route-here"], AIPageFinder.Rank([.. pages.AsEnumerable().Reverse()], ["news"], "en"));
        }

        /// <summary>When both titles name the same number of terms the page is judged by the title in the chat language.</summary>
        [Fact]
        public void Rank_ChatLanguageTitle_WinsATie()
        {
            var pages = new List<AIChatFinderPageResult>
            {
                Page("/mixed-one", "Alpha Beta Gamma", "Alpha"),
                Page("/mixed-two", "Alpha Beta", "Alpha Gamma Delta")
            };

            Assert.Equal("/mixed-one", AIPageFinder.Rank(pages, ["alpha"], "es")[0]);
            Assert.Equal("/mixed-two", AIPageFinder.Rank(pages, ["alpha"], "en")[0]);
        }

        /// <summary>The pages and the terms are required.</summary>
        [Fact]
        public void Rank_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => AIPageFinder.Rank(null!, ["a"], "en"));
            Assert.Throws<ArgumentNullException>(() => AIPageFinder.Rank([], null!, "en"));
            Assert.Throws<ArgumentNullException>(() => AIPageFinder.IsAvailable(null!));
        }

        private static List<AIChatFinderPageResult> RelatedCatalog()
        {
            return
            [
                Page("/", "Dashboard", "Panel Principal", null, null, "The home page."),
                Page("/diocese", "Diocese", "Diócesis", "Directory", "Directorio", "The diocese profile."),
                Page("/diocese-calendar", "Diocese Calendar", "Calendario De La Diócesis", "Administration", "Administración", "The calendar of the events of the diocese, read-only."),
                Page("/diocese-directory", "Diocese Directory", "Directorio De La Diócesis", "Directory", "Directorio", "The diocese directory."),
                Page("/parishes", "Parish", "Parroquias", "Directory", "Directorio", "The parishes of the diocese."),
                Page("/add-parish", "Add Parish", "Agregar Parroquia", "Parish", "Parroquias", "The form to add a parish."),
                Page("/parish-profile", "Parish Profile", "Perfil De La Parroquia", "Parish", "Parroquias", "The profile of a parish."),
                Page("/vicariates", "Vicariates", "Vicariatos", "Directory", "Directorio", "The vicariates."),
                Page("/announcements", "Announcements", "Anuncios", "Communication", "Comunicación", "The announcements."),
                Page("/events", "Events", "Eventos", "Communication", "Comunicación", "The events."),
                Page("/communication-center/:tab?", "Communication Center Tabs", "Pestañas", null, null, "One address per tab."),
                Page("/hidden-calendar", "Hidden Calendar", "Calendario Oculto", null, null, "This page is listed in the menu but is not available in the portal yet: it has no screen, form or action.")
            ];
        }

        /// <summary>A question that names a page the user is not on ranks that page first: the Diocese Calendar from the dashboard, with the portal word "diocese" counting less than "calendar".</summary>
        [Fact]
        public void RankRelated_AViewQuestionNamingAPage_GivesThatPageFirst()
        {
            var routes = AIPageFinder.RankRelated(RelatedCatalog(), "How do I view the diocese calendar?", "en", AIChatLimits.DiocesePortal, "/", AINavigationLimits.RelatedMaxPages);

            Assert.Equal("/diocese-calendar", routes[0]);
            Assert.True(routes.Count <= AINavigationLimits.RelatedMaxPages);
        }

        /// <summary>"How do I add a new parish to the diocese?": the add, new and portal words do not decide, the topic is the parish; the Add Parish page comes before the Parish list, and the Diocese pages stay out.</summary>
        [Fact]
        public void RankRelated_AnAddQuestion_PrefersTheAddPageThenTheList()
        {
            var routes = AIPageFinder.RankRelated(RelatedCatalog(), "How do I add a new parish to the diocese?", "en", AIChatLimits.DiocesePortal, "/", AINavigationLimits.RelatedMaxPages);

            Assert.Equal(["/add-parish", "/parishes"], routes);
        }

        /// <summary>The page the user is on is never returned (its help is already in the prompt).</summary>
        [Fact]
        public void RankRelated_TheCurrentPage_IsSkipped()
        {
            var routes = AIPageFinder.RankRelated(RelatedCatalog(), "How do I view the diocese calendar?", "en", AIChatLimits.DiocesePortal, "/diocese-calendar", AINavigationLimits.RelatedMaxPages);

            Assert.DoesNotContain("/diocese-calendar", routes);
        }

        /// <summary>
        /// A question that names the whole title of a page of several words ("My Household") brings that page in, even when "my" is a word the topic search skips and the Add, Edit and Details pages and the list of the same topic would
        /// otherwise fill both places. A one-word title ("Households") gets no such bonus.
        /// </summary>
        /// <param name="question">The question asked from the dashboard.</param>
        /// <param name="expectedFirst">The form or details page the task words ask for, which stays first.</param>
        [Theory]
        [InlineData("how do I add a new record in My Household?", "/add-household")]
        [InlineData("how do I edit My Household", "/edit-household")]
        [InlineData("My Household details", "/household-details")]
        public void RankRelated_AQuestionNamingAWholeTitle_KeepsThatPage(string question, string expectedFirst)
        {
            var pages = new List<AIChatFinderPageResult>
            {
                Page("/my-household", "My Household", "Mi Hogar", "My Family", "Mi Familia"),
                Page("/households", "Households", "Hogares"),
                Page("/add-household", "Add Household", "Agregar Hogar", "Households", "Hogares"),
                Page("/edit-household", "Edit Household", "Editar Hogar", "Households", "Hogares"),
                Page("/household-details", "Household Details", "Detalles Del Hogar", "Households", "Hogares"),
                Page("/mass-schedule", "Mass Schedule", "Horario De Misas"),
                Page("/family-statistics", "Family Statistics", "Estadísticas Familiares")
            };

            var routes = AIPageFinder.RankRelated(pages, question, "en", AIChatLimits.ParishPortal, "/", AINavigationLimits.RelatedMaxPages);

            Assert.Equal(expectedFirst, routes[0]);
            Assert.Contains("/my-household", routes);
        }

        /// <summary>A message with no topic word, a page that is not available and a route with a parameter never give a page.</summary>
        [Theory]
        [InlineData("How do I add one?")]
        [InlineData("hello")]
        [InlineData("")]
        public void RankRelated_NoSubjectWord_GivesNothing(string message)
        {
            Assert.Empty(AIPageFinder.RankRelated(RelatedCatalog(), message, "en", AIChatLimits.DiocesePortal, "/", AINavigationLimits.RelatedMaxPages));
        }

        /// <summary>An unavailable page and a route with a ":" parameter are never returned, even when the question names them.</summary>
        [Fact]
        public void RankRelated_UnavailableAndParameterRoutes_AreNeverReturned()
        {
            var routes = AIPageFinder.RankRelated(RelatedCatalog(), "hidden calendar tabs communication", "en", AIChatLimits.DiocesePortal, "/", AINavigationLimits.RelatedMaxPages);

            Assert.DoesNotContain("/hidden-calendar", routes);
            Assert.DoesNotContain("/communication-center/:tab?", routes);
        }

        /// <summary>A Spanish question ranks the page by its Spanish title and the how-to word "agregar" does not decide.</summary>
        [Fact]
        public void RankRelated_ASpanishQuestion_FindsThePageByItsSpanishTitle()
        {
            var routes = AIPageFinder.RankRelated(RelatedCatalog(), "¿Cómo agrego una parroquia?", "es", AIChatLimits.DiocesePortal, "/", AINavigationLimits.RelatedMaxPages);

            Assert.Equal("/add-parish", routes[0]);
        }

        /// <summary>The number of pages returned never exceeds the maximum, and a maximum of zero gives none.</summary>
        [Fact]
        public void RankRelated_Maximum_IsHonored()
        {
            Assert.Single(AIPageFinder.RankRelated(RelatedCatalog(), "parish profile", "en", AIChatLimits.DiocesePortal, null, 1));
            Assert.Empty(AIPageFinder.RankRelated(RelatedCatalog(), "parish profile", "en", AIChatLimits.DiocesePortal, null, 0));
        }

        /// <summary>
        /// Questions about the whole system are overview requests (English and Spanish); questions about a page, a change or a long text are not.
        /// </summary>
        /// <param name="message">The user's message.</param>
        /// <param name="expected">True when it is an overview request.</param>
        [Theory]
        [InlineData("Give me an overview of the system", true)]
        [InlineData("Explain the portal", true)]
        [InlineData("What can I do?", true)]
        [InlineData("Getting started", true)]
        [InlineData("Dame un resumen del sistema", true)]
        [InlineData("¿Qué puedo hacer?", true)]
        [InlineData("Summarize what I can do on the Parish page", false)]
        [InlineData("Give me an overview of this page", false)]
        [InlineData("How do I add a parish?", false)]
        [InlineData("Add a new announcement to the system", false)]
        [InlineData("", false)]
        public void IsOverviewRequest_DecidesByTheWordsOfTheMessage(string message, bool expected)
        {
            Assert.Equal(expected, AIPageFinder.IsOverviewRequest(message));
        }

        /// <summary>
        /// The portal map groups the menu pages by their parent, leaves out forms, pages with parameters and pages not available, uses the Spanish titles for a Spanish chat, and gives no map for an empty catalog.
        /// </summary>
        [Fact]
        public void BuildPortalMap_GroupsTheMenuPages_AndSkipsFormsAndUnavailablePages()
        {
            var pages = new List<AIChatFinderPageResult>
            {
                Page("/parishes", "Parish", "Parroquias", "Directory", "Directorio", "The parishes."),
                Page("/vicariates", "Vicariates", "Vicariatos", "Directory", "Directorio", "The vicariates."),
                Page("/add-parish", "Add Parish", "Agregar Parroquia", "Directory", "Directorio", "The form."),
                Page("/communication-center/:tab?", "Communication Center", "Centro De Comunicacion", "Directory", "Directorio", "Messages."),
                Page("/institute", "Institute", "Instituto", "Directory", "Directorio", "The Institute menu entry, which is not built yet: the page only shows Coming Soon."),
                Page("/announcements", "Announcements", "Anuncios", null, null, "The announcements.")
            };

            Assert.Equal("Directory: Parish, Vicariates\nAnnouncements", AIPageFinder.BuildPortalMap(pages, "en"));
            Assert.Equal("Directorio: Parroquias, Vicariatos\nAnuncios", AIPageFinder.BuildPortalMap(pages, "es"));
            Assert.Equal(string.Empty, AIPageFinder.BuildPortalMap([], "en"));
        }

        /// <summary>
        /// The titles of routes come in the chat language, a route with a parameter is also found by its base route, and a route not in the catalog has none.
        /// </summary>
        [Fact]
        public void TitlesOf_GivesTheTitleByRoute_AlsoByTheBaseRoute()
        {
            var pages = new List<AIChatFinderPageResult> { Page("/parishes", "Parish", "Parroquias"), Page("/communication-center/:tab?", "Communication Center", "Centro De Comunicacion") };

            var english = AIPageFinder.TitlesOf(pages, ["/parishes", "/communication-center", "/unknown"], "en");
            var spanish = AIPageFinder.TitlesOf(pages, ["/parishes"], "es");

            Assert.Equal("Parish", english["/parishes"]);
            Assert.Equal("Communication Center", english["/communication-center"]);
            Assert.False(english.ContainsKey("/unknown"));
            Assert.Equal("Parroquias", spanish["/parishes"]);
        }
    }
}
