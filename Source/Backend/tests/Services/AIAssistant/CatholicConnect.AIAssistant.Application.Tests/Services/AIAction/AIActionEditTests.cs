namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the change of an existing record (the first one is the Diocese vicariate, <c>UpdateVicariate</c>): the entry mirrors the portal's real update endpoint; the model gives the current name and only the values that change;
    /// the server finds the record by its name, reads it with the user's token and composes the complete body with only those values replaced; a record that cannot be found, is not unique, would not change or cannot be sent back
    /// exactly is never prepared; and the approval is one PUT of exactly the frozen payload.
    /// </summary>
    public class AIActionEditTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionResolver> _logger = new();

        private const string SaintPaul = """{"id":7,"name":"Saint Paul","vicarId":31,"startedOn":"2015-03-01T00:00:00","establishedOn":"2016-04-02T00:00:00","mobile":"(555) 123-4567","landline":"(555) 765-4321","email":"paul@example.org","notes":"Meets monthly."}""";

        private static AIPortalApiResponse Ok(string data)
        {
            return new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = data };
        }

        private static string Query(AIPortalApiRequest request, string key)
        {
            return request.Query.FirstOrDefault(pair => pair.Key == key).Value ?? string.Empty;
        }

        private AIActionResolver Resolver(string list = """{"items":[{"id":7,"name":"Saint Paul"}],"totalCount":1}""", string detail = SaintPaul)
        {
            _portal.Reader = request => request.Route.EndsWith("GetVicariates", StringComparison.Ordinal) ? Ok(list) : request.Route.EndsWith("GetVicariate", StringComparison.Ordinal) ? Ok(detail) : new AIPortalApiResponse();
            return new AIActionResolver(_portal, ChatTestData.DioceseUser(), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), _logger);
        }

        private static AIActionRequest Ask(string fields)
        {
            var parsed = AIActionRouter.Parse("{\"action\":\"UpdateVicariate\",\"fields\":{" + fields + "}}", AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal), _today);
            Assert.Equal(AIActionParseKind.Request, parsed.Kind);
            return parsed.Request!;
        }

        private static string Source(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "..")), "src", .. parts]));
        }

        // ---- the catalog entry ----

        /// <summary>The entry goes to the portal's real update endpoint (a PUT guarded by the vicariate feature), reads the real list and detail endpoints, and its limits are the create action's own.</summary>
        [Fact]
        public void Entry_MirrorsTheRealUpdateEndpoint()
        {
            var entry = AIActionCatalog.Find("diocese", "UpdateVicariate")!;
            string source = Source("Services", "Diocese", "CatholicConnect.Diocese.API", "Controllers", "Vicariate", "VicariateController.cs");

            Assert.Equal(("api/v1/Vicariate/UpdateVicariate", AIPortalApiMethod.Put), (entry.Route, entry.Method));
            Assert.Contains("[FeatureAccess(DioceseFeature.Vicariate)]", source, StringComparison.Ordinal);
            Assert.Matches(@"\[HttpPut\]\s*\[ActionName\(ApiActionName\.Diocese\.UpdateVicariate\)\]", source);
            Assert.Matches(@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.GetVicariates\)\]", source);
            Assert.Matches(@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.GetVicariate\)\]", source);
            Assert.Equal(("api/v1/Vicariate/GetVicariates", "api/v1/Vicariate/GetVicariate"), (entry.Edit!.ListRoute, entry.Edit.DetailRoute));
            var create = AIActionCatalog.Find("diocese", "AddVicariate")!;
            foreach (string name in new[] { "name", "startedOn", "establishedOn", "mobile", "landline", "email" })
            {
                var change = entry.Fields.Single(field => field.Name == name);
                var add = create.Fields.Single(field => field.Name == name);
                Assert.Equal((add.Type, add.MaxLength, add.Pattern, add.NotInFuture), (change.Type, change.MaxLength, change.Pattern, change.NotInFuture));
                Assert.False(change.Required);
            }

            Assert.True(entry.Fields.Single(field => field.Name == AIActionEdit.FindField).NotSent);
            Assert.False(entry.HasForm());
        }

        /// <summary>The model is told to give the current name and only what changes, and never sees the fields the server fills in.</summary>
        [Fact]
        public void ActionsBlock_NamesTheFindFieldAndHidesTheDerivedOnes()
        {
            string block = AIActionRouter.BuildActionsBlock(AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [9]), [], _today);
            string line = block.Split('\n').Single(text => text.Contains("UpdateVicariate:", StringComparison.Ordinal));
            string fields = line[line.IndexOf("Fields:", StringComparison.Ordinal)..];

            Assert.Contains("find", line, StringComparison.Ordinal);
            Assert.Contains("ONLY the fields that change", line, StringComparison.Ordinal);
            Assert.DoesNotContain("vicarId", fields, StringComparison.Ordinal);
            Assert.DoesNotContain("notes", fields, StringComparison.Ordinal);
        }

        /// <summary>The check of the model's reply: the current name is required, a derived field cannot be given, and a changed value follows the create rules.</summary>
        [Fact]
        public void Parse_NeedsTheCurrentNameAndRefusesDerivedFields()
        {
            var actions = AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal);

            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse("""{"action":"UpdateVicariate","fields":{"email":"a@b.org"}}""", actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse("""{"action":"UpdateVicariate","fields":{"find":"Saint Paul","vicarId":"5"}}""", actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse("""{"action":"UpdateVicariate","fields":{"find":"Saint Paul","email":"not an address"}}""", actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Request, AIActionRouter.Parse("""{"action":"UpdateVicariate","fields":{"find":"Saint Paul","email":"a@b.org"}}""", actions, _today).Kind);
        }

        // ---- the resolve step ----

        /// <summary>A change of one value finds the record by its name, reads it, and keeps every other value exactly as the portal holds it; the body is the complete update body and never carries the find field.</summary>
        [Fact]
        public async Task Resolve_OneValueChanged_ComposesTheCompleteBody()
        {
            var result = await Resolver().ResolveAsync(Ask("\"find\":\"saint paul\",\"email\":\"new@example.org\""), "diocese");

            Assert.NotNull(result.Request);
            Assert.Equal(["GetVicariates", "GetVicariate"], _portal.Reads.Select(read => read.Route.Split('/')[^1]));
            Assert.Equal("saint paul", Query(_portal.Reads[0], "search"));
            Assert.Equal("7", Query(_portal.Reads[1], "id"));
            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(result.Request.Action, result.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value)));
            var root = body.RootElement;
            Assert.Equal((7, "Saint Paul", "2015-03-01", "2016-04-02"), (root.GetProperty("id").GetInt32(), root.GetProperty("name").GetString(), root.GetProperty("startedOn").GetString(), root.GetProperty("establishedOn").GetString()));
            Assert.Equal(("(555) 123-4567", "(555) 765-4321", "new@example.org", 31, "Meets monthly."), (root.GetProperty("mobile").GetString(), root.GetProperty("landline").GetString(), root.GetProperty("email").GetString(), root.GetProperty("vicarId").GetInt32(), root.GetProperty("notes").GetString()));
            Assert.False(root.TryGetProperty("find", out _));
        }

        /// <summary>A new name replaces the name and the card names the vicariate as the portal knows it today.</summary>
        [Fact]
        public async Task Resolve_NewName_TheTitleIsTheCurrentName()
        {
            var result = await Resolver().ResolveAsync(Ask("\"find\":\"Saint Paul\",\"name\":\"Saint Paul The Apostle\""), "diocese");

            var values = result.Request!.Fields.ToDictionary(item => item.Key, item => (string?)item.Value);
            Assert.Equal("Change Vicariate: Saint Paul", AIActionPayload.BuildCardTitle(result.Request.Action, values));
            Assert.Equal("Saint Paul The Apostle", values["name"]);
            Assert.Contains(AIActionPayload.BuildCardRows(result.Request.Action, values), row => row.Label == "Vicariate" && row.Value == "Saint Paul");
            Assert.DoesNotContain(AIActionPayload.BuildCardRows(result.Request.Action, values), row => row.Label is "Vicar" or "Notes");
        }

        /// <summary>No vicariate with that name, or several, is a problem the model must tell the user; nothing is guessed and no detail is read.</summary>
        [Fact]
        public async Task Resolve_NoneOrSeveral_GivesAProblemForTheModel()
        {
            var none = await Resolver("""{"items":[],"totalCount":0}""").ResolveAsync(Ask("\"find\":\"Nowhere\",\"email\":\"a@b.org\""), "diocese");
            var several = await Resolver("""{"items":[{"id":7,"name":"Saint Paul North"},{"id":8,"name":"Saint Paul South"}],"totalCount":2}""").ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"a@b.org\""), "diocese");

            Assert.Null(none.Request);
            Assert.Contains("find: no vicariate named \"Nowhere\"", Assert.Single(none.Problems), StringComparison.Ordinal);
            Assert.Null(several.Request);
            Assert.Contains("Saint Paul North; Saint Paul South", Assert.Single(several.Problems), StringComparison.Ordinal);
            Assert.DoesNotContain(_portal.Reads, read => read.Route.EndsWith("GetVicariate", StringComparison.Ordinal));
        }

        /// <summary>No new value, or a value equal to what the portal holds, is nothing to change: the model is told and no card is prepared.</summary>
        [Fact]
        public async Task Resolve_NothingChanges_GivesAProblem()
        {
            var noValue = await Resolver().ResolveAsync(Ask("\"find\":\"Saint Paul\""), "diocese");
            var same = await Resolver().ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"paul@example.org\",\"startedOn\":\"2015-03-01\""), "diocese");

            Assert.Null(noValue.Request);
            Assert.Equal(AIActionPrompt.ResolveNoChangeGiven, Assert.Single(noValue.Problems));
            Assert.Null(same.Request);
            Assert.Equal(AIActionPrompt.ResolveNothingToChange, Assert.Single(same.Problems));
        }

        /// <summary>A read that fails, an answer for another record, and a value the portal holds that cannot be sent back exactly are failures, never a guess or a silent change.</summary>
        [Fact]
        public async Task Resolve_UnreadableOrInexactRecord_Fails()
        {
            var listFails = new AIActionResolver(_portal, ChatTestData.DioceseUser(), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), _logger);
            _portal.Reader = _ => new AIPortalApiResponse { Answered = true, HttpStatus = 500 };
            Assert.True((await listFails.ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"a@b.org\""), "diocese")).Failed);

            Assert.True((await Resolver(detail: SaintPaul.Replace("\"id\":7", "\"id\":8", StringComparison.Ordinal)).ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"a@b.org\""), "diocese")).Failed);
            Assert.True((await Resolver(detail: SaintPaul.Replace("Meets monthly.", "  Meets monthly.  \\n\\n\\n\\nTwice.", StringComparison.Ordinal)).ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"a@b.org\""), "diocese")).Failed);
            Assert.True((await Resolver(detail: SaintPaul.Replace("(555) 123-4567", "5551234567", StringComparison.Ordinal)).ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"a@b.org\""), "diocese")).Failed);
        }

        // ---- approve ----

        /// <summary>Approving sends ONE PUT to the fixed update route with exactly the frozen payload; the portal's message is shown unchanged.</summary>
        [Fact]
        public async Task Approve_IsOnePutOfTheFrozenPayload()
        {
            var resolved = (await Resolver().ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"new@example.org\""), "diocese")).Request!;
            var repository = new FakeAIActionRepository();
            var chat = new FakeAIChatRepository();
            chat.Access!.AccountParishId = null;
            var send = new FakePortalApiClient { Response = new AIPortalApiResponse { Answered = true, HttpStatus = 200, Message = "Updated successfully." } };
            send.Reader = _ => Ok(SaintPaul);
            var service = new AIActionService(repository, chat, send, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting { ActionsEnabled = true }), Options.Create(new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test" }), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), new CapturingLogger<AIActionService>());
            var card = await service.CreateProposalAsync(new AIActionProposalRequest { AccountId = 5, ConversationId = 500, MessageId = 8, Portal = "diocese", Request = resolved });

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card!.Id });

            Assert.Equal((ErrorCodes.Success, "Updated successfully."), (result.StatusCode, result.StatusMessage));
            var sent = Assert.Single(send.Requests);
            Assert.Equal((AIPortalApiMethod.Put, "api/v1/Vicariate/UpdateVicariate", "diocese"), (sent.Method, sent.Route, sent.Portal));
            Assert.Equal(AIActionPayload.BuildBody(resolved.Action, AIActionPayload.ReadPayloadValues(repository.Rows[0].PayloadJson)!), sent.Body);
            using var body = JsonDocument.Parse(sent.Body);
            Assert.Equal(("new@example.org", 7), (body.RootElement.GetProperty("email").GetString(), body.RootElement.GetProperty("id").GetInt32()));
        }
        /// <summary>Somebody else changed the record after the card was made: approving sends NOTHING (a stale card never overwrites or reverts it), the message says so, and the result is a failed card.</summary>
        [Fact]
        public async Task Approve_RecordChangedAfterTheCard_SendsNothing()
        {
            var resolved = (await Resolver().ResolveAsync(Ask("\"find\":\"Saint Paul\",\"email\":\"new@example.org\""), "diocese")).Request!;
            var repository = new FakeAIActionRepository();
            var chat = new FakeAIChatRepository();
            chat.Access!.AccountParishId = null;
            var send = new FakePortalApiClient { Response = new AIPortalApiResponse { Answered = true, HttpStatus = 200, Message = "Updated successfully." } };
            send.Reader = _ => Ok(SaintPaul.Replace("\"vicarId\":31", "\"vicarId\":32", StringComparison.Ordinal));
            var service = new AIActionService(repository, chat, send, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting { ActionsEnabled = true }), Options.Create(new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test" }), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), new CapturingLogger<AIActionService>());
            var card = await service.CreateProposalAsync(new AIActionProposalRequest { AccountId = 5, ConversationId = 500, MessageId = 8, Portal = "diocese", Request = resolved });

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card!.Id });

            Assert.Empty(send.Requests);
            Assert.Equal(AIActionMessages.RecordChanged, result.StatusMessage);
            Assert.NotEqual(ErrorCodes.Success, result.StatusCode);
        }
    }
}
