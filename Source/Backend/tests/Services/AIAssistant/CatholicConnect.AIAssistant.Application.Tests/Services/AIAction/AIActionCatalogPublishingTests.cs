namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the publishing actions of <see cref="AIActionCatalog"/> (news, event, circular and newsletter of both portals, <c>AIActionCatalog.Publishing</c>) and for the name lookup that resolves a category, issuer or
    /// publication in words: every action is allowed, offered, mirrors the real endpoint and the limits of the shared portal code (read from its source files, so a drift there is noticed here), creates a DRAFT only, and never
    /// carries an audience, a role or a parish list; the resolver turns a name into the portal's own id (exactly one match), tells the model what to ask when none or several fit, and never guesses.
    /// </summary>
    public class AIActionCatalogPublishingTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionResolver> _logger = new();

        private static string Backend()
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
        }

        private static string Source(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([Backend(), "src", .. parts]));
        }

        private static int Limit(string file, string name)
        {
            return int.Parse(Regex.Match(Source("Shared", "Common", "DPCommon", "CatholicConnect.DPCommon.Infrastructure", "Constants", file), $@"\b{name}\s*=\s*(\d[\d_]*)").Groups[1].Value.Replace("_", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
        }

        private static AIActionDefinition Action(string portal, string code)
        {
            return AIActionCatalog.Find(portal, code)!;
        }

        private static AIPortalApiResponse Ok(string data)
        {
            return new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = data };
        }

        private AIActionResolver Resolver()
        {
            return new AIActionResolver(_portal, ChatTestData.DioceseUser(), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 5, 7, TimeSpan.Zero)), _logger);
        }

        private const string NewsOptions = """{"categories":[{"id":3,"name":"Diocese News","isSystem":true},{"id":4,"name":"Youth","isSystem":false},{"id":5,"name":"Youth Sports","isSystem":false}],"roles":[{"id":1,"name":"Admin"}],"parishes":[{"id":9,"name":"Saint Mary"}]}""";

        private static AIActionRequest Request(string portal, string code, Dictionary<string, string?> raw)
        {
            var action = Action(portal, code);
            var canonical = AIActionRouter.Canonicalize(action.ToRequestView(), raw, _today);
            Assert.Empty(canonical.Problems);
            return new AIActionRequest { Action = action, Fields = canonical.Values };
        }

        /// <summary>Gets, per action: the portal, the code, the route, the feature id and the controller file of the shared portal code.</summary>
        public static IEnumerable<object[]> Shapes =>
        [
            ["diocese", "CreateNews", "api/v1/News/SaveNews", AIActionFeatureIds.Diocese.News, "News/NewsController.cs"],
            ["diocese", "CreateEvent", "api/v1/ChurchEvent/SaveEvent", AIActionFeatureIds.Diocese.Events, "ChurchEvent/ChurchEventController.cs"],
            ["diocese", "CreateCircular", "api/v1/Circular/SaveCircular", AIActionFeatureIds.Diocese.Circulars, "Circular/CircularController.cs"],
            ["diocese", "CreateNewsletter", "api/v1/Newsletter/SaveNewsletter", AIActionFeatureIds.Diocese.Newsletter, "Newsletter/NewsletterController.cs"],
            ["parish", "CreateNews", "api/v1/News/SaveNews", AIActionFeatureIds.Parish.News, "News/NewsController.cs"],
            ["parish", "CreateEvent", "api/v1/ChurchEvent/SaveEvent", AIActionFeatureIds.Parish.Events, "ChurchEvent/ChurchEventController.cs"],
            ["parish", "CreateCircular", "api/v1/Circular/SaveCircular", AIActionFeatureIds.Parish.Circulars, "Circular/CircularController.cs"],
            ["parish", "CreateNewsletter", "api/v1/Newsletter/SaveNewsletter", AIActionFeatureIds.Parish.Newsletters, "Newsletter/NewsletterController.cs"]
        ];

        /// <summary>Gets, per action: the portal, the code, a field and the limit (file, constant) it must equal.</summary>
        public static IEnumerable<object[]> Limits =>
        [
            ["diocese", "CreateNews", "title", "NewsLimits.cs", "TitleMaxLength"],
            ["diocese", "CreateNews", "author", "NewsLimits.cs", "AuthorMaxLength"],
            ["diocese", "CreateNews", "shortDescription", "NewsLimits.cs", "ShortDescriptionMaxLength"],
            ["parish", "CreateNews", "title", "NewsLimits.cs", "TitleMaxLength"],
            ["diocese", "CreateEvent", "title", "NewsLimits.cs", "TitleMaxLength"],
            ["diocese", "CreateEvent", "venueName", "ChurchEventLimits.cs", "VenueNameMaxLength"],
            ["diocese", "CreateEvent", "address", "ChurchEventLimits.cs", "AddressMaxLength"],
            ["diocese", "CreateEvent", "costInfo", "ChurchEventLimits.cs", "CostInfoMaxLength"],
            ["diocese", "CreateEvent", "contactName", "ChurchEventLimits.cs", "ContactNameMaxLength"],
            ["diocese", "CreateEvent", "contactEmail", "ChurchEventLimits.cs", "ContactEmailMaxLength"],
            ["parish", "CreateEvent", "contactPhone", "ChurchEventLimits.cs", "ContactPhoneMaxLength"],
            ["diocese", "CreateCircular", "circularNumber", "CircularLimits.cs", "CircularNumberMaxLength"],
            ["diocese", "CreateCircular", "readOutInstruction", "CircularLimits.cs", "ReadOutInstructionMaxLength"],
            ["parish", "CreateCircular", "title", "NewsLimits.cs", "TitleMaxLength"],
            ["diocese", "CreateNewsletter", "issuePeriod", "NewsletterLimits.cs", "IssuePeriodMaxLength"],
            ["diocese", "CreateNewsletter", "externalUrl", "NewsLimits.cs", "UrlMaxLength"],
            ["parish", "CreateNewsletter", "shortDescription", "NewsLimits.cs", "ShortDescriptionMaxLength"]
        ];

        /// <summary>Gets, per action: the portal, the code, what the model gives, and the properties of the body that is sent (comma separated, sorted).</summary>
        public static IEnumerable<object[]> BodyCases =>
        [
            ["diocese", "CreateNews", """{"category":"Youth","title":"Camp is open","newsDate":"2026-12-12","shortDescription":"Sign up now."}""", "allParishes,categoryId,newsDate,newsType,publishAt,shortDescription,status,title"],
            ["parish", "CreateNews", """{"category":"Youth","title":"Camp is open","newsDate":"2026-12-12","shortDescription":"Sign up now."}""", "categoryId,newsDate,newsType,publishAt,shortDescription,status,title"],
            ["diocese", "CreateEvent", """{"category":"Youth","title":"Retreat","startDate":"2026-12-20","endDate":"2026-12-21","shortDescription":"A quiet weekend."}""", "allParishes,categoryId,endDate,isAllDay,publishAt,shortDescription,startDate,status,title"],
            ["parish", "CreateCircular", """{"category":"Youth","issuer":"Youth","title":"Notice","issueDate":"2026-12-12","shortDescription":"Please read."}""", "categoryId,issueDate,issuedById,publishAt,shortDescription,status,title"],
            ["diocese", "CreateNewsletter", """{"publication":"Youth","title":"Winter issue","issueDate":"2026-12-12"}""", "allParishes,issueDate,publicationId,publishAt,sourceType,status,title"]
        ];

        // ---- the catalog entries ----

        /// <summary>Every publishing action is offered to its portal, passes the restricted-activity check, is unique, has Title Case and non-empty texts, uses a feature id of the portal's own menu and an existing controller action.</summary>
        [Theory]
        [MemberData(nameof(Shapes))]
        public void EveryAction_IsAllowedOfferedAndWellFormed(string portal, string code, string route, int featureId, string controllerFile)
        {
            ArgumentNullException.ThrowIfNull(route);
            var action = Action(portal, code);
            string featureFile = portal == "diocese" ? Source("Services", "Diocese", "CatholicConnect.Diocese.Application", "Constants", "DioceseFeature.cs") : Source("Services", "Parish", "CatholicConnect.Parish.Application", "Constants", "ParishFeature.cs");
            string controller = Source("Services", portal == "diocese" ? "Diocese" : "Parish", $"CatholicConnect.{(portal == "diocese" ? "Diocese" : "Parish")}.API", "Controllers", controllerFile);
            string portalName = portal == "diocese" ? "Diocese" : "Parish";

            Assert.NotNull(action);
            Assert.True(AIRestrictedActivity.IsActionAllowed(action));
            Assert.Contains(action, AIActionCatalog.ForPortal(portal));
            Assert.Equal(1, AIActionCatalog.All.Count(item => item.Portal == portal && item.Code == code));
            Assert.Equal(route, action.Route);
            Assert.Equal(AIPortalApiMethod.Post, action.Method);
            Assert.Equal(featureId, action.FeatureId);
            Assert.Matches($@"\b[A-Za-z]+\s*=\s*{featureId}\b", featureFile);
            Assert.Equal(action.Title, string.Join(' ', action.Title.Split(' ').Select(word => char.ToUpperInvariant(word[0]) + word[1..])));
            Assert.All(action.Nouns, noun => Assert.Matches("^[a-z]+( [a-z]+)*$", noun));
            Assert.False(string.IsNullOrWhiteSpace(action.PageTitle));
            Assert.InRange(action.Description.Length, 20, 320);
            Assert.Contains(action.Fields, field => field.Name == action.TitleField);
            Assert.Contains($"ApiActionName.{portalName}.{route[(route.LastIndexOf('/') + 1)..]}", controller, StringComparison.Ordinal);
            Assert.All(action.NameLookups, lookup => Assert.Contains($"ApiActionName.{portalName}.{lookup.OptionsRoute[(lookup.OptionsRoute.LastIndexOf('/') + 1)..]}", controller, StringComparison.Ordinal));
        }

        /// <summary>The chat creates a DRAFT only and never chooses an audience: the status is a derived single-option choice, the published-from instant is filled by the server, no role or parish list is a field, and the model can give none of the derived fields.</summary>
        [Theory]
        [MemberData(nameof(Shapes))]
        public void EveryAction_CreatesADraftAndCarriesNoAudience(string portal, string code, string route, int featureId, string controllerFile)
        {
            ArgumentNullException.ThrowIfNull(route);
            ArgumentNullException.ThrowIfNull(controllerFile);
            var action = Action(portal, code);

            var status = Assert.Single(action.Fields, field => field.Name == "status");
            Assert.Equal(AIActionFieldType.Choice, status.Type);
            Assert.True(status.Derived);
            Assert.Equal([("Draft", 1)], status.Options.Select(option => (option.Label, option.Value)));
            Assert.Equal("Draft", status.DefaultValue);
            var publishAt = Assert.Single(action.Fields, field => field.Name == "publishAt");
            Assert.True(publishAt.Derived);
            Assert.True(publishAt.FillNow);
            Assert.DoesNotContain(action.Fields, field => field.Name is "roleIds" or "parishIds" or "tags" or "isFeatured" or "expiresAt");
            Assert.All(action.Fields.Where(field => field.Derived), field => Assert.DoesNotContain(action.GetRequestedFields(), requested => requested.Name == field.Name));
            Assert.NotEmpty(action.NameLookups);
            Assert.Equal(portal == "diocese", action.Fields.Any(field => field.Name == "allParishes"));
            Assert.NotEqual(0, featureId);
        }

        /// <summary>Each name lookup points at a required text field that is not sent and at a derived number field that is sent, on a fixed route of the portal.</summary>
        [Theory]
        [MemberData(nameof(Shapes))]
        public void EveryNameLookup_PairsATextNameWithADerivedId(string portal, string code, string route, int featureId, string controllerFile)
        {
            ArgumentNullException.ThrowIfNull(route);
            ArgumentNullException.ThrowIfNull(controllerFile);
            var action = Action(portal, code);

            Assert.NotEqual(0, featureId);
            foreach (var lookup in action.NameLookups)
            {
                var name = Assert.Single(action.Fields, field => field.Name == lookup.NameField);
                var id = Assert.Single(action.Fields, field => field.Name == lookup.IdField);
                Assert.Equal(AIActionFieldType.Text, name.Type);
                Assert.True(name.Required);
                Assert.True(name.NotSent);
                Assert.False(name.Derived);
                Assert.Equal(AIActionFieldType.Number, id.Type);
                Assert.True(id.Derived);
                Assert.True(id.CardHidden);
                Assert.StartsWith("api/v1/", lookup.OptionsRoute, StringComparison.Ordinal);
                Assert.DoesNotContain("..", lookup.OptionsRoute, StringComparison.Ordinal);
                Assert.Matches("^[a-z]+$", lookup.ListProperty);
            }
        }

        /// <summary>The text limits equal the portal's own constants (the catalog's rich-text fields may be lower than the portal's 100,000).</summary>
        [Theory]
        [MemberData(nameof(Limits))]
        public void Limits_EqualThePortalsOwn(string portal, string code, string field, string file, string constant)
        {
            Assert.Equal(Limit(file, constant), Action(portal, code).Fields.Single(item => item.Name == field).MaxLength);
        }

        /// <summary>The rich-text fields stay at or under the portal's limit and are sent as encoded paragraphs.</summary>
        [Fact]
        public void RichTextFields_AreWithinThePortalLimit()
        {
            int limit = Limit("NewsLimits.cs", "DescriptionMaxLength");
            var richFields = AIActionCatalog.All.Where(action => action.NameLookups.Count > 0).SelectMany(action => action.Fields).Where(field => field.SendAsRichText).ToList();

            Assert.NotEmpty(richFields);
            Assert.All(richFields, field => Assert.InRange(field.MaxLength, 1, limit));
        }

        /// <summary>The news type is the portal's own (Diocese 2, Parish 3) and cannot be anything else.</summary>
        [Fact]
        public void NewsType_IsFixedPerPortal()
        {
            Assert.Equal((2, 2, "2"), (Action("diocese", "CreateNews").Fields.Single(field => field.Name == "newsType").Min, Action("diocese", "CreateNews").Fields.Single(field => field.Name == "newsType").Max, Action("diocese", "CreateNews").Fields.Single(field => field.Name == "newsType").DefaultValue));
            Assert.Equal((3, 3, "3"), (Action("parish", "CreateNews").Fields.Single(field => field.Name == "newsType").Min, Action("parish", "CreateNews").Fields.Single(field => field.Name == "newsType").Max, Action("parish", "CreateNews").Fields.Single(field => field.Name == "newsType").DefaultValue));
        }

        /// <summary>The model may name only the fields it is told about: a derived field or an id is refused.</summary>
        [Theory]
        [InlineData("""{"action":"CreateNews","fields":{"category":"Youth","categoryId":4,"title":"x","newsDate":"2026-12-12","shortDescription":"y"}}""")]
        [InlineData("""{"action":"CreateNews","fields":{"category":"Youth","status":"Published","title":"x","newsDate":"2026-12-12","shortDescription":"y"}}""")]
        [InlineData("""{"action":"CreateNews","fields":{"category":"Youth","publishAt":"2026-12-12T00:00:00Z","title":"x","newsDate":"2026-12-12","shortDescription":"y"}}""")]
        [InlineData("""{"action":"CreateNews","fields":{"category":"Youth","allParishes":false,"title":"x","newsDate":"2026-12-12","shortDescription":"y"}}""")]
        public void Parse_ADerivedFieldGivenByTheModel_IsRefused(string reply)
        {
            var result = AIActionRouter.Parse(reply, AIActionCatalog.ForPortal("diocese"), _today);

            Assert.Equal(AIActionParseKind.Invalid, result.Kind);
        }

        // ---- the resolve step ----

        /// <summary>A name that fits exactly one option becomes the portal's own id and name; the draft status, the portal's news type, the audience and the published-from instant are filled by the server; the body holds exactly the portal properties.</summary>
        [Theory]
        [MemberData(nameof(BodyCases))]
        public async Task Resolve_AOneMatchName_FillsTheIdAndTheFixedValues(string portal, string code, string given, string properties)
        {
            _portal.Reader = request => Ok(request.Route.Contains("Newsletter", StringComparison.Ordinal) ? """{"publications":[{"id":2,"name":"Youth"}]}""" : request.Route.Contains("Circular", StringComparison.Ordinal) ? """{"categories":[{"id":4,"name":"Youth"}],"issuers":[{"id":8,"name":"Youth"}]}""" : NewsOptions.Replace("Youth Sports", "Sports", StringComparison.Ordinal));
            var raw = JsonSerializer.Deserialize<Dictionary<string, string?>>(given)!;

            var result = await Resolver().ResolveAsync(Request(portal, code, raw), portal);

            Assert.NotNull(result.Request);
            Assert.Equal("Draft", result.Request.Fields["status"]);
            Assert.Equal("2026-12-10T09:05:07Z", result.Request.Fields["publishAt"]);
            var body = JsonNode.Parse(AIActionPayload.BuildBody(result.Request.Action, result.Request.Fields.ToDictionary(pair => pair.Key, pair => (string?)pair.Value)))!.AsObject();
            Assert.Equal(properties, string.Join(',', body.Select(pair => pair.Key).Order(StringComparer.Ordinal)));
            Assert.Equal(1, body["status"]!.GetValue<int>());
            Assert.DoesNotContain("category", body.Select(pair => pair.Key));
            Assert.All(_portal.Reads, read => Assert.StartsWith("api/v1/", read.Route, StringComparison.Ordinal));
        }

        /// <summary>The portal's own name replaces the typed one, the id is the portal's, and a Diocese item reaches every parish only as a draft (the card says so).</summary>
        [Fact]
        public async Task Resolve_TheCardShowsThePortalsNameAndTheDraftAudience()
        {
            _portal.Reader = _ => Ok(NewsOptions);
            var request = Request("diocese", "CreateNews", new Dictionary<string, string?> { ["category"] = "youth", ["title"] = "Camp", ["newsDate"] = "2026-12-12", ["shortDescription"] = "Sign up." });

            var result = await Resolver().ResolveAsync(request, "diocese");

            Assert.Equal(("Youth", "4"), (result.Request!.Fields["category"], result.Request.Fields["categoryId"]));
            var rows = AIActionPayload.BuildCardRows(result.Request.Action, result.Request.Fields.ToDictionary(pair => pair.Key, pair => (string?)pair.Value));
            Assert.Contains(rows, row => row is { Label: "Category", Value: "Youth" });
            Assert.Contains(rows, row => row is { Label: "Status", Value: "Draft" });
            Assert.Contains(rows, row => row is { Label: "Reaches", Value: "Every Parish" });
            Assert.DoesNotContain(rows, row => row.Label is "Category Id" or "News Type" or "Published From");
            Assert.Equal(["api/v1/News/GetNewsOptions"], _portal.Reads.Select(read => read.Route));
        }

        /// <summary>A circular names two options of one options answer: the portal is read once.</summary>
        [Fact]
        public async Task Resolve_TwoNamesOfOneRoute_ReadTheRouteOnce()
        {
            _portal.Reader = _ => Ok("""{"categories":[{"id":4,"name":"Pastoral"}],"issuers":[{"id":8,"name":"Bishop's Office"}]}""");
            var request = Request("diocese", "CreateCircular", new Dictionary<string, string?> { ["category"] = "pastoral", ["issuer"] = "Bishop's  office", ["title"] = "Lent", ["issueDate"] = "2026-12-12", ["shortDescription"] = "Rules." });

            var result = await Resolver().ResolveAsync(request, "diocese");

            Assert.NotNull(result.Request);
            Assert.Equal(("Pastoral", "4", "Bishop's Office", "8"), (result.Request.Fields["category"], result.Request.Fields["categoryId"], result.Request.Fields["issuer"], result.Request.Fields["issuedById"]));
            Assert.Single(_portal.Reads);
        }

        /// <summary>A name that fits nothing is not turned into an id: the model hears the options and asks the user.</summary>
        [Fact]
        public async Task Resolve_NoMatch_ListsTheOptionsForTheUser()
        {
            _portal.Reader = _ => Ok(NewsOptions);
            var request = Request("diocese", "CreateNews", new Dictionary<string, string?> { ["category"] = "Weather", ["title"] = "Camp", ["newsDate"] = "2026-12-12", ["shortDescription"] = "Sign up." });

            var result = await Resolver().ResolveAsync(request, "diocese");

            Assert.Null(result.Request);
            Assert.False(result.Failed);
            string problem = Assert.Single(result.Problems);
            Assert.Contains("Diocese News; Youth; Youth Sports", problem, StringComparison.Ordinal);
            Assert.Contains("category", problem, StringComparison.Ordinal);
        }

        /// <summary>A name that fits several options is not guessed: the candidates are offered.</summary>
        [Fact]
        public async Task Resolve_SeveralMatches_OffersTheCandidates()
        {
            _portal.Reader = _ => Ok("""{"categories":[{"id":4,"name":"Youth Camp"},{"id":5,"name":"Youth Sports"},{"id":6,"name":"Seniors"}]}""");
            var request = Request("diocese", "CreateNews", new Dictionary<string, string?> { ["category"] = "Youth", ["title"] = "Camp", ["newsDate"] = "2026-12-12", ["shortDescription"] = "Sign up." });

            var result = await Resolver().ResolveAsync(request, "diocese");

            Assert.Null(result.Request);
            string problem = Assert.Single(result.Problems);
            Assert.Contains("several options match", problem, StringComparison.Ordinal);
            Assert.Contains("Youth Camp; Youth Sports", problem, StringComparison.Ordinal);
            Assert.DoesNotContain("Seniors", problem, StringComparison.Ordinal);
        }

        /// <summary>A portal that cannot be read, or that offers nothing to choose from, is a failure (nothing is prepared), never a guess.</summary>
        [Theory]
        [InlineData(500, """{"categories":[]}""")]
        [InlineData(200, """{"categories":[]}""")]
        [InlineData(200, """{"other":[]}""")]
        public async Task Resolve_PortalFailsOrOffersNothing_Fails(int status, string data)
        {
            _portal.Reader = _ => new AIPortalApiResponse { Answered = true, HttpStatus = status, Data = data };
            var request = Request("diocese", "CreateNews", new Dictionary<string, string?> { ["category"] = "Youth", ["title"] = "Camp", ["newsDate"] = "2026-12-12", ["shortDescription"] = "Sign up." });

            var result = await Resolver().ResolveAsync(request, "diocese");

            Assert.Null(result.Request);
            Assert.True(result.Failed);
        }

        /// <summary>The matching is exact first, then by start, then by content, ignoring case and spaces; an id of zero or an entry with no name is skipped.</summary>
        [Fact]
        public void NameLookups_MatchExactThenStartThenContent()
        {
            var items = AIActionNameLookups.ReadItems(JsonNode.Parse("""{"Categories":[{"id":1,"name":"Youth"},{"id":2,"name":"Youth  Sports"},{"id":0,"name":"Zero"},{"id":3,"name":" "},{"id":4},{"id":5,"name":"Parish Life"}]}""")!.AsObject(), "categories");

            Assert.Equal([(1, "Youth"), (2, "Youth Sports"), (5, "Parish Life")], items.Select(item => (item.Id, item.Name)));
            Assert.Equal(1, AIActionNameLookups.Match(" YOUTH ", items).Match!.Id);
            Assert.Equal(2, AIActionNameLookups.Match("youth sp", items).Match!.Id);
            Assert.Equal(5, AIActionNameLookups.Match("life", items).Match!.Id);
            Assert.Null(AIActionNameLookups.Match("", items).Match);
            Assert.Null(AIActionNameLookups.Match("weather", items).Match);
            Assert.Empty(AIActionNameLookups.ReadItems(new JsonObject(), "categories"));
        }

        /// <summary>The same checks apply when the approval re-reads the frozen payload: the stored derived values pass the catalog again.</summary>
        [Fact]
        public async Task Resolve_TheFrozenValuesPassTheCatalogAgain()
        {
            _portal.Reader = _ => Ok(NewsOptions);
            var request = Request("diocese", "CreateEvent", new Dictionary<string, string?> { ["category"] = "Youth", ["title"] = "Retreat", ["startDate"] = "2026-12-20", ["endDate"] = "2026-12-21", ["timeFrom"] = "09:30", ["shortDescription"] = "Quiet." });

            var result = await Resolver().ResolveAsync(request, "diocese");

            var again = AIActionRouter.Canonicalize(result.Request!.Action, result.Request.Fields.ToDictionary(pair => pair.Key, pair => (string?)pair.Value), _today);
            Assert.Empty(again.Problems);
            Assert.Equal(result.Request.Fields.OrderBy(pair => pair.Key, StringComparer.Ordinal), again.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        }

        /// <summary>An event cannot end before it starts, and a time must be a 24-hour time (the portal checks again).</summary>
        [Fact]
        public void Parse_EventDatesAndTimes_AreChecked()
        {
            var action = Action("diocese", "CreateEvent").ToRequestView();
            var raw = new Dictionary<string, string?> { ["category"] = "Youth", ["title"] = "Retreat", ["startDate"] = "2026-12-21", ["endDate"] = "2026-12-20", ["timeFrom"] = "25:00", ["shortDescription"] = "Quiet." };

            var checkedValues = AIActionRouter.Canonicalize(action, raw, _today);

            Assert.Contains(checkedValues.Problems, problem => problem.StartsWith("endDate: may not be before startDate", StringComparison.Ordinal));
            Assert.Contains(checkedValues.Problems, problem => problem.StartsWith("timeFrom: not in the expected format", StringComparison.Ordinal));
        }
    }
}
