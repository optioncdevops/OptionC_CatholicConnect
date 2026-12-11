namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIActionResolver"/>, the resolve step of a proposal that names people: each person and role must match exactly one entry of the portal's own lists (read with the user's token), otherwise the model is told
    /// what to ask; the add-members action reads the record and its members and composes the complete list (existing members kept with their ids, new people appended, duplicates never added); a read that fails is a failure and
    /// never a guess; and the composed change is approved as one PUT of exactly the frozen payload.
    /// </summary>
    public class AIActionResolverTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionResolver> _logger = new();

        private static readonly string[] _people =
        [
            """{"id":11,"name":"Fr. John Smith","personGroup":"Clergy"}""",
            """{"id":12,"name":"Mary Jones","personGroup":"Staff"}""",
            """{"id":13,"name":"John Doe","personGroup":"Staff"}""",
            """{"id":14,"name":"Peter Brown","personGroup":"Administrator"}""",
            """{"id":15,"name":"Ann Clark","personGroup":"Staff"}"""
        ];

        private static AIPortalApiResponse Ok(string data)
        {
            return new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = data };
        }

        private static string Query(AIPortalApiRequest request, string key)
        {
            return request.Query.FirstOrDefault(pair => pair.Key == key).Value ?? string.Empty;
        }

        private AIActionResolver Resolver()
        {
            _portal.Reader ??= Reader();
            return new AIActionResolver(_portal, ChatTestData.DioceseUser(), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), _logger);
        }

        private static Func<AIPortalApiRequest, AIPortalApiResponse> Reader(string detail = "", string list = "")
        {
            return request =>
            {
                if (request.Route.EndsWith("Options", StringComparison.Ordinal))
                {
                    string search = Query(request, "search");
                    var matching = _people.Where(person => search.Length == 0 || JsonDocument.Parse(person).RootElement.GetProperty("name").GetString()!.Contains(search, StringComparison.OrdinalIgnoreCase));
                    return Ok($$"""{"roles":[{"id":1,"name":"Director"},{"id":2,"name":"President"},{"id":5,"name":"Secretary"},{"id":8,"name":"Member"}],"people":[{{string.Join(',', matching)}}]}""");
                }

                if (request.Route.Contains("/GetCommissions", StringComparison.Ordinal))
                {
                    return Ok(list.Length > 0 ? list : """{"items":[{"id":7,"name":"Liturgy And Worship"}],"totalCount":1}""");
                }

                return Ok(detail.Length > 0 ? detail : Commission());
            };
        }

        private static string Commission(string vision = "Our vision", string members = "")
        {
            string kept = members.Length > 0 ? members : """{"id":71,"userId":11,"personName":"Fr. John Smith","managementRoleId":1,"managementRoleName":"Director","dateFrom":"2015-01-15T00:00:00","dateTo":null,"status":1},{"id":72,"userId":13,"personName":"John Doe","managementRoleId":8,"managementRoleName":"Member","dateFrom":"2016-03-01T00:00:00","dateTo":"2020-06-30T00:00:00","status":3}""";
            return $$"""{"id":7,"kind":3,"name":"Liturgy And Worship","establishedOn":"2015-01-15T00:00:00","isActive":true,"vision":{{JsonSerializer.Serialize(vision)}},"mission":"Our mission","description":null,"allowPriestNun":true,"allowStaff":true,"members":[{{kept}}]}""";
        }

        private static AIActionRequest Create(params (string Name, string Role)[] members)
        {
            var action = AIActionCatalog.Find("diocese", "CreateCommission")!;
            var raw = new Dictionary<string, string?> { ["name"] = "Commission For Liturgy", ["establishedOn"] = "01/15/2015" };
            var canonical = AIActionRouter.Canonicalize(action.ToRequestView(), raw, _today);
            Assert.Empty(canonical.Problems);
            return new AIActionRequest { Action = action, Fields = canonical.Values, Members = [.. members.Select(member => new AIActionMemberRequest { Name = member.Name, Role = member.Role })] };
        }

        private static AIActionRequest Add(string name, params (string Name, string Role)[] members)
        {
            var action = AIActionCatalog.Find("diocese", "AddCommissionMember")!;
            return new AIActionRequest { Action = action, Fields = new Dictionary<string, string> { ["name"] = name }, Members = [.. members.Select(member => new AIActionMemberRequest { Name = member.Name, Role = member.Role })] };
        }

        // ---- create ----

        /// <summary>A create that names nobody reads nothing from the portal and is passed through.</summary>
        [Fact]
        public async Task Resolve_CreateWithNoMembers_ReadsNothing()
        {
            var request = Create();

            var result = await Resolver().ResolveAsync(request, "diocese");

            Assert.Same(request, result.Request);
            Assert.Empty(_portal.Reads);
        }

        /// <summary>Each name matched by exactly one person and one role is filled in with the portal's own ids and names; the date of joining is today and the status Active; the reads use the fixed options route with the name as the search.</summary>
        [Fact]
        public async Task Resolve_OneMatchEach_FillsTheRowsWithThePortalsOwnData()
        {
            var result = await Resolver().ResolveAsync(Create(("Mary Jones", "Secretary"), ("john smith", "director")), "diocese");

            Assert.NotNull(result.Request);
            var rows = AIActionMembers.Parse(result.Request.Fields["members"])!;
            Assert.Equal([(12, "Mary Jones", 5, "Secretary", "2026-12-10", 1), (11, "Fr. John Smith", 1, "Director", "2026-12-10", 1)], rows.Select(row => (row.UserId, row.Person, row.RoleId, row.Role, row.DateFrom, row.Status)));
            Assert.All(rows, row => Assert.Null(row.Id));
            Assert.Empty(result.Request.Members);
            Assert.All(_portal.Reads, read => Assert.Equal("api/v1/Commission/GetCommissionOptions", read.Route));
            Assert.Equal(["Mary Jones", "john smith"], _portal.Reads.Select(read => Query(read, "search")));
            Assert.All(_portal.Reads, read => Assert.Equal("50", Query(read, "pageSize")));
            Assert.Equal("2015-01-15", result.Request.Fields["establishedOn"]);
            Assert.Equal("true", result.Request.Fields["isActive"]);
        }

        /// <summary>The card shows each new member as a readable line (the person and the role), never an id.</summary>
        [Fact]
        public async Task Resolve_TheCardShowsNamesAndRolesNeverIds()
        {
            var result = await Resolver().ResolveAsync(Create(("Mary Jones", "Secretary")), "diocese");

            var rows = AIActionPayload.BuildCardRows(result.Request!.Action, result.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal));

            Assert.Equal("Mary Jones - Secretary", rows.Single(row => row.Label == "Members").Value);
            Assert.Equal("Active", rows.Single(row => row.Label == "Status").Value);
            Assert.Equal("2015-01-15", rows.Single(row => row.Label == "Establishment Date").Value);
            Assert.DoesNotContain(rows, row => row.Value.Contains("userId", StringComparison.Ordinal) || row.Value.Contains("\"id\"", StringComparison.Ordinal));
        }

        /// <summary>A name that matches nobody is a problem for the model (not a failure): it must ask the user for the full name; nothing is prepared.</summary>
        [Fact]
        public async Task Resolve_NoPersonFound_TellsTheModelToAsk()
        {
            var result = await Resolver().ResolveAsync(Create(("Zacharias Quill", "Member")), "diocese");

            Assert.Null(result.Request);
            Assert.False(result.Failed);
            Assert.Equal(["members[1]: no active person matching \"Zacharias Quill\" is in the portal's list; ask the user for the full name as the portal shows it."], result.Problems);
        }

        /// <summary>A name that fits several people names the candidates (with their group) so the model can ask which one; it never chooses.</summary>
        [Fact]
        public async Task Resolve_SeveralPeopleFound_NamesTheCandidates()
        {
            var result = await Resolver().ResolveAsync(Create(("John", "Member")), "diocese");

            Assert.Null(result.Request);
            string problem = Assert.Single(result.Problems);
            Assert.Contains("several active people match \"John\": Fr. John Smith (Clergy), John Doe (Staff)", problem, StringComparison.Ordinal);
        }

        /// <summary>A role that is not one of the portal's office-bearer roles lists the roles for the model to offer.</summary>
        [Fact]
        public async Task Resolve_UnknownRole_ListsTheRoles()
        {
            var result = await Resolver().ResolveAsync(Create(("Mary Jones", "Chairman Of Nothing")), "diocese");

            Assert.Null(result.Request);
            Assert.Equal(["members[1]: \"Chairman Of Nothing\" is not one of the portal's office-bearer roles. The roles are: Director, President, Secretary, Member. Ask the user which role."], result.Problems);
        }

        /// <summary>A role that is the start of exactly one role name is accepted; one that fits several is not.</summary>
        [Fact]
        public void Resolve_RolePrefix_IsAcceptedOnlyWhenOneRoleFits()
        {
            var roles = new List<AIPortalRoleOption> { new() { Id = 2, Name = "President" }, new() { Id = 3, Name = "Vice President" }, new() { Id = 6, Name = "Assistant Secretary" }, new() { Id = 5, Name = "Secretary" }, new() { Id = 9, Name = "Second Reader" } };

            Assert.Equal(2, AIActionMembers.MatchRole("pres", roles)?.Id);
            Assert.Equal(5, AIActionMembers.MatchRole("secretary", roles)?.Id);
            Assert.Null(AIActionMembers.MatchRole("se", roles));
            Assert.Null(AIActionMembers.MatchRole("president of the world", roles));
        }

        /// <summary>When the portal gives no answer, or refuses, the proposal fails (the user is told so); it is never guessed.</summary>
        [Theory]
        [InlineData(false, 0)]
        [InlineData(true, 403)]
        [InlineData(true, 500)]
        public async Task Resolve_PortalReadFails_IsAFailure(bool answered, int status)
        {
            _portal.Reader = _ => new AIPortalApiResponse { Answered = answered, HttpStatus = status };

            var result = await Resolver().ResolveAsync(Create(("Mary Jones", "Member")), "diocese");

            Assert.True(result.Failed);
            Assert.Null(result.Request);
            Assert.Empty(result.Problems);
        }

        /// <summary>Nobody named ("*"): the first people of the portal's own list, in its own order, are named to the model to offer; nobody is added.</summary>
        [Fact]
        public async Task Resolve_NobodyNamed_OffersThePortalsOwnFirstPeople()
        {
            var result = await Resolver().ResolveAsync(Create(("*", "Member"), ("*", "Member")), "diocese");

            Assert.Null(result.Request);
            string problem = Assert.Single(result.Problems);
            Assert.Contains("starts with: Fr. John Smith (Clergy), Mary Jones (Staff), John Doe (Staff), Peter Brown (Administrator), Ann Clark (Staff)", problem, StringComparison.Ordinal);
            Assert.Contains("add the first 2 of this list", problem, StringComparison.Ordinal);
            Assert.Contains("never invent a person", problem, StringComparison.Ordinal);
            var read = Assert.Single(_portal.Reads);
            Assert.Equal(string.Empty, Query(read, "search"));
        }

        /// <summary>When the portal has nobody to offer, the model is told so.</summary>
        [Fact]
        public async Task Resolve_NobodyNamedAndNobodyListed_SaysSo()
        {
            _portal.Reader = _ => Ok("""{"roles":[{"id":8,"name":"Member"}],"people":[]}""");

            var result = await Resolver().ResolveAsync(Create(("*", "Member")), "diocese");

            Assert.Equal([AIActionPrompt.ResolveNoPeople], result.Problems);
        }

        /// <summary>The same person in the same role named twice becomes one row.</summary>
        [Fact]
        public async Task Resolve_TheSamePairTwice_IsAddedOnce()
        {
            var result = await Resolver().ResolveAsync(Create(("Mary Jones", "Member"), ("mary jones", "member")), "diocese");

            Assert.Single(AIActionMembers.Parse(result.Request!.Fields["members"])!);
        }

        // ---- add members to an existing commission ----

        /// <summary>The commission is found by name (list read), read with its members (detail read), the new people are appended after the existing ones, and every other value is carried unchanged; nothing is removed.</summary>
        [Fact]
        public async Task Resolve_Add_ComposesTheCompleteListAndKeepsTheExistingMembers()
        {
            var result = await Resolver().ResolveAsync(Add("liturgy and worship", ("Mary Jones", "Secretary"), ("Ann Clark", "Member")), "diocese");

            var request = result.Request!;
            var rows = AIActionMembers.Parse(request.Fields["members"])!;
            Assert.Equal([71, 72, null, null], rows.Select(row => row.Id));
            Assert.Equal(["Fr. John Smith", "John Doe", "Mary Jones", "Ann Clark"], rows.Select(row => row.Person));
            Assert.Equal(("2016-03-01", "2020-06-30", 3), (rows[1].DateFrom, rows[1].DateTo, rows[1].Status));
            Assert.Equal(("7", "Liturgy And Worship", "2015-01-15", "true", "Our vision", "Our mission"), (request.Fields["id"], request.Fields["name"], request.Fields["establishedOn"], request.Fields["isActive"], request.Fields["vision"], request.Fields["mission"]));
            Assert.False(request.Fields.ContainsKey("description"));
            Assert.Equal(("true", "true"), (request.Fields["allowPriestNun"], request.Fields["allowStaff"]));
            Assert.Equal(["api/v1/Commission/GetCommissions", "api/v1/Commission/GetCommission", "api/v1/Commission/GetCommissionOptions", "api/v1/Commission/GetCommissionOptions"], _portal.Reads.Select(read => read.Route));
            Assert.Equal("liturgy and worship", Query(_portal.Reads[0], "search"));
            Assert.Equal("7", Query(_portal.Reads[1], "id"));
        }

        /// <summary>The card of the composed change shows who is added and how many existing members stay, not the carried values.</summary>
        [Fact]
        public async Task Resolve_Add_TheCardShowsTheAddedNamesAndTheKeptCount()
        {
            var result = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Secretary"), ("Ann Clark", "Member")), "diocese");

            var rows = AIActionPayload.BuildCardRows(result.Request!.Action, result.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal));

            Assert.Equal([("Commission Name", "Liturgy And Worship"), ("Adding", "Mary Jones - Secretary\nAnn Clark - Member"), ("Existing Members Kept", "2")], rows.Select(row => (row.Label, row.Value)));
            Assert.Equal("Add Commission Members: Liturgy And Worship", AIActionPayload.BuildCardTitle(result.Request.Action, result.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal)));
        }

        /// <summary>A person who already holds that role in the commission is not added: the model is told so; nothing is prepared.</summary>
        [Fact]
        public async Task Resolve_Add_AnExistingPairIsNotAdded()
        {
            var result = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Fr. John Smith", "Director")), "diocese");

            Assert.Null(result.Request);
            Assert.Equal(["members[1]: Fr. John Smith already holds the role Director in this commission. Leave that person out of the request and tell the user."], result.Problems);
        }

        /// <summary>The same person in another role is a different row and is added.</summary>
        [Fact]
        public async Task Resolve_Add_TheSamePersonInAnotherRoleIsAdded()
        {
            var result = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Fr. John Smith", "Secretary")), "diocese");

            var rows = AIActionMembers.Parse(result.Request!.Fields["members"])!;
            Assert.Equal(3, rows.Count);
            Assert.Equal((11, 5), (rows[2].UserId, rows[2].RoleId));
            Assert.Null(rows[2].Id);
        }

        /// <summary>A commission that is not found, or several that fit, is a problem for the model with the names to offer.</summary>
        [Fact]
        public async Task Resolve_Add_RecordNotFoundOrAmbiguous_TellsTheModel()
        {
            _portal.Reader = Reader(list: """{"items":[],"totalCount":0}""");
            var none = await Resolver().ResolveAsync(Add("Nothing Here", ("Mary Jones", "Member")), "diocese");
            _portal.Reader = Reader(list: """{"items":[{"id":7,"name":"Liturgy Commission"},{"id":8,"name":"Liturgy Committee"}],"totalCount":2}""");
            var several = await Resolver().ResolveAsync(Add("Liturgy", ("Mary Jones", "Member")), "diocese");

            Assert.Equal(["name: no commission named \"Nothing Here\" was found in this diocese. Ask the user for the exact name."], none.Problems);
            Assert.Equal(["name: several commission records match \"Liturgy\": Liturgy Commission; Liturgy Committee. Ask the user which one (offer them as options with an ask)."], several.Problems);
            Assert.Null(none.Request);
            Assert.Null(several.Request);
        }

        /// <summary>When the member list of the commission cannot be read (no list in the answer, a refused read), nothing is prepared: it is a failure, because a PUT without the existing members would remove them.</summary>
        [Fact]
        public async Task Resolve_Add_MemberListCannotBeRead_IsAFailure()
        {
            _portal.Reader = request => request.Route.EndsWith("GetCommission", StringComparison.Ordinal) ? Ok("""{"id":7,"name":"Liturgy And Worship","establishedOn":"2015-01-15T00:00:00","isActive":true}""") : Reader()(request);
            var noMembers = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Member")), "diocese");
            _portal.Reader = request => request.Route.EndsWith("GetCommission", StringComparison.Ordinal) ? new AIPortalApiResponse { Answered = true, HttpStatus = 404 } : Reader()(request);
            var refused = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Member")), "diocese");

            Assert.True(noMembers.Failed);
            Assert.True(refused.Failed);
            Assert.Null(noMembers.Request);
        }

        /// <summary>An existing text that could not be sent back exactly as the portal holds it (here, extra blank lines the chat would collapse) refuses the action instead of changing the text silently.</summary>
        [Fact]
        public async Task Resolve_Add_ATextThatCannotBeKeptExactlyIsAFailure()
        {
            _portal.Reader = Reader(detail: Commission(vision: "First\n\n\n\nSecond"));

            var result = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Member")), "diocese");

            Assert.True(result.Failed);
        }

        /// <summary>A commission that would pass 200 members is refused with a problem for the model.</summary>
        [Fact]
        public async Task Resolve_Add_MoreThan200Members_IsAProblem()
        {
            string many = string.Join(',', Enumerable.Range(1, 200).Select(index => $$"""{"id":{{index}},"userId":{{index + 1000}},"personName":"Person {{index}}","managementRoleId":8,"managementRoleName":"Member","dateFrom":"2016-01-01T00:00:00","dateTo":null,"status":1}"""));
            _portal.Reader = Reader(detail: Commission(members: many));

            var result = await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Member")), "diocese");

            Assert.Null(result.Request);
            Assert.Equal([string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveTooManyMembers, "200")], result.Problems);
        }

        // ---- matching ----

        /// <summary>A person is matched by the whole name first; one found person is accepted only when the page was not full; none or several give the candidates.</summary>
        [Fact]
        public void MatchPerson_FollowsTheRules()
        {
            var people = new List<AIPortalPersonOption> { new() { Id = 1, Name = "Ann Lee" }, new() { Id = 2, Name = "Ann Lee Jones" } };

            Assert.Equal(1, AIActionMembers.MatchPerson("  ann   LEE ", people, 50).Match?.Id);
            Assert.Null(AIActionMembers.MatchPerson("Ann", people, 50).Match);
            Assert.Equal(2, AIActionMembers.MatchPerson("Lee Jones", [people[1]], 50).Match?.Id);
            Assert.Null(AIActionMembers.MatchPerson("Lee Jones", [people[1]], 1).Match);
            Assert.Empty(AIActionMembers.MatchPerson("Zed", [], 50).Candidates);
            Assert.Equal(2, AIActionMembers.MatchPerson("Ann Lee", [people[0], new AIPortalPersonOption { Id = 3, Name = "ann lee" }], 50).Candidates.Count);
        }

        // ---- approve: the composed PUT ----

        /// <summary>Approving the composed change sends ONE PUT to the fixed Update route with exactly the frozen payload (the body equals what the card was built from), the existing members with their ids and the new ones without; the portal's message is shown unchanged.</summary>
        [Fact]
        public async Task Approve_TheComposedChangeIsOnePutOfTheFrozenPayload()
        {
            var resolved = (await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Secretary")), "diocese")).Request!;
            var repository = new FakeAIActionRepository();
            var chat = new FakeAIChatRepository();
            chat.Access!.AccountParishId = null;
            var send = new FakePortalApiClient { Response = new AIPortalApiResponse { Answered = true, HttpStatus = 200, Message = "Updated successfully." } };
            send.Reader = _portal.Reader;
            var service = new AIActionService(repository, chat, send, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting { ActionsEnabled = true }), Options.Create(new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test" }), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), new CapturingLogger<AIActionService>());
            var card = await service.CreateProposalAsync(new AIActionProposalRequest { AccountId = 5, ConversationId = 500, MessageId = 8, Portal = "diocese", Request = resolved });

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card!.Id });

            Assert.Equal((ErrorCodes.Success, "Updated successfully."), (result.StatusCode, result.StatusMessage));
            var sent = Assert.Single(send.Requests);
            Assert.Equal((AIPortalApiMethod.Put, "api/v1/Commission/UpdateCommission", "diocese"), (sent.Method, sent.Route, sent.Portal));
            var stored = AIActionPayload.ReadPayloadValues(repository.Rows[0].PayloadJson)!;
            Assert.Equal(AIActionPayload.BuildBody(resolved.Action, stored), sent.Body);
            using var body = JsonDocument.Parse(sent.Body);
            var members = body.RootElement.GetProperty("members").EnumerateArray().ToList();
            Assert.Equal(7, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal("Liturgy And Worship", body.RootElement.GetProperty("name").GetString());
            Assert.Equal(3, members.Count);
            Assert.Equal([71, 72], members.Take(2).Select(member => member.GetProperty("id").GetInt32()));
            Assert.False(members[2].TryGetProperty("id", out _));
            Assert.Equal((12, 5, "2026-12-10", 1), (members[2].GetProperty("userId").GetInt32(), members[2].GetProperty("managementRoleId").GetInt32(), members[2].GetProperty("dateFrom").GetString(), members[2].GetProperty("status").GetInt32()));
            Assert.DoesNotContain(members, member => member.TryGetProperty("person", out _) || member.TryGetProperty("role", out _));
        }

        /// <summary>A frozen member list that was changed after the hash was taken (a person swapped) is not sent.</summary>
        [Fact]
        public async Task Approve_ATamperedMemberListIsNotSent()
        {
            var resolved = (await Resolver().ResolveAsync(Add("Liturgy And Worship", ("Mary Jones", "Secretary")), "diocese")).Request!;
            var repository = new FakeAIActionRepository();
            var chat = new FakeAIChatRepository();
            chat.Access!.AccountParishId = null;
            var send = new FakePortalApiClient();
            var service = new AIActionService(repository, chat, send, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting { ActionsEnabled = true }), Options.Create(new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test" }), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), new CapturingLogger<AIActionService>());
            var card = await service.CreateProposalAsync(new AIActionProposalRequest { AccountId = 5, ConversationId = 500, MessageId = 8, Portal = "diocese", Request = resolved });
            repository.Rows[0].PayloadJson = repository.Rows[0].PayloadJson.Replace("\\u0022userId\\u0022:12", "\\u0022userId\\u0022:14", StringComparison.Ordinal);
            Assert.NotEqual(AIActionPayload.ComputeHash(repository.Rows[0].PayloadJson), repository.Rows[0].PayloadHash);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card!.Id });

            Assert.Equal(AIActionMessages.PayloadChanged, result.StatusMessage);
            Assert.Empty(send.Requests);
        }
    }
}
