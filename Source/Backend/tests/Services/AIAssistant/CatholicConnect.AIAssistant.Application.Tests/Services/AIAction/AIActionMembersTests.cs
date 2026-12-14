namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIActionMembers"/>: the canonical text of the resolved member rows, the checks that mirror the portal's member rules, the lines of the card and the part of the body that is sent.
    /// </summary>
    public class AIActionMembersTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private static readonly AIActionField _field = AIActionCatalog.Find("diocese", "CreateCommission")!.GetMembersField()!;

        private static AIActionMemberRow Row(int userId = 12, int roleId = 5, string from = "2026-12-10", int? id = null, string? to = null, int status = 1)
        {
            return new AIActionMemberRow { Id = id, UserId = userId, Person = "Mary Jones", RoleId = roleId, Role = "Secretary", DateFrom = from, DateTo = to, Status = status };
        }

        /// <summary>The canonical text round trips, leaves out a missing id and exit date, and the same rows always give the same text (the hash depends on it).</summary>
        [Fact]
        public void SerializeAndParse_RoundTripTheCanonicalText()
        {
            var rows = new List<AIActionMemberRow> { Row(id: 71), Row(userId: 13, to: "2026-12-01", status: 3, from: "2020-01-01") };

            string text = AIActionMembers.Serialize(rows);

            Assert.Equal("[{\"id\":71,\"userId\":12,\"person\":\"Mary Jones\",\"roleId\":5,\"role\":\"Secretary\",\"dateFrom\":\"2026-12-10\",\"status\":1},{\"userId\":13,\"person\":\"Mary Jones\",\"roleId\":5,\"role\":\"Secretary\",\"dateFrom\":\"2020-01-01\",\"dateTo\":\"2026-12-01\",\"status\":3}]", text);
            Assert.Equal(text, AIActionMembers.Serialize(AIActionMembers.Parse(text)!));
            Assert.Null(AIActionMembers.Parse("not json"));
            Assert.Null(AIActionMembers.Parse("{\"a\":1}"));
            Assert.Null(AIActionMembers.Parse("[null]"));
            Assert.Null(AIActionMembers.Parse(" "));
        }

        /// <summary>Rows that keep the portal's member rules have no problem.</summary>
        [Fact]
        public void Check_ValidRows_HaveNoProblem()
        {
            Assert.Empty(AIActionMembers.Check([Row(), Row(userId: 13), Row(roleId: 8, id: 5, from: "2015-02-01")], _field, new DateOnly(2015, 1, 15), _today));
        }

        /// <summary>Every rule of the portal's member validator: person and role from the portal, joining not in the future and not before the establishment date, the status 1 to 3, the exit date exactly with Exit and between joining and today, no pair twice, at most 200.</summary>
        [Theory]
        [InlineData("userZero")]
        [InlineData("futureJoin")]
        [InlineData("beforeEstablished")]
        [InlineData("badStatus")]
        [InlineData("exitWithoutDate")]
        [InlineData("dateWithoutExit")]
        [InlineData("exitBeforeJoin")]
        [InlineData("exitFuture")]
        [InlineData("badDate")]
        [InlineData("noName")]
        [InlineData("duplicatePair")]
        [InlineData("duplicateId")]
        public void Check_BreakingARule_IsAProblem(string rule)
        {
            List<AIActionMemberRow> rows = rule switch
            {
                "userZero" => [Row(userId: 0)],
                "futureJoin" => [Row(from: "2026-12-11")],
                "beforeEstablished" => [Row(from: "2015-01-14")],
                "badStatus" => [Row(status: 4)],
                "exitWithoutDate" => [Row(status: 3)],
                "dateWithoutExit" => [Row(to: "2026-12-01")],
                "exitBeforeJoin" => [Row(from: "2026-12-05", to: "2026-12-01", status: 3)],
                "exitFuture" => [Row(from: "2026-12-05", to: "2026-12-20", status: 3)],
                "badDate" => [Row(from: "12/10/2026")],
                "noName" => [new AIActionMemberRow { UserId = 1, RoleId = 1, Person = " ", Role = "Member", DateFrom = "2026-12-10" }],
                "duplicatePair" => [Row(), Row()],
                _ => [Row(userId: 1, id: 5), Row(userId: 2, id: 5)]
            };

            Assert.NotEmpty(AIActionMembers.Check(rows, _field, new DateOnly(2015, 1, 15), _today));
        }

        /// <summary>No rows and more rows than the portal's limit are problems.</summary>
        [Fact]
        public void Check_EmptyAndTooMany_AreProblems()
        {
            var many = Enumerable.Range(1, 201).Select(index => Row(userId: index)).ToList();

            Assert.NotEmpty(AIActionMembers.Check([], _field, null, _today));
            Assert.Equal(["members: at most 200 people"], AIActionMembers.Check(many, _field, null, _today));
            Assert.Empty(AIActionMembers.Check(many.Take(200).ToList(), _field, null, _today));
        }

        /// <summary>The card lines are the person and the role of the new rows only; the body rows carry the ids, the role id, the dates and the status, never the names.</summary>
        [Fact]
        public void CardLinesAndBodyRows_AreBuiltFromTheSameRows()
        {
            var rows = new List<AIActionMemberRow> { Row(id: 71, userId: 11), Row() };

            Assert.Equal(["Mary Jones - Secretary"], AIActionMembers.BuildAddedLines(rows));
            string body = AIActionMembers.BuildBodyRows(rows).ToJsonString();
            Assert.Equal("[{\"id\":71,\"userId\":11,\"managementRoleId\":5,\"dateFrom\":\"2026-12-10\",\"dateTo\":null,\"status\":1},{\"userId\":12,\"managementRoleId\":5,\"dateFrom\":\"2026-12-10\",\"dateTo\":null,\"status\":1}]", body);
        }

        /// <summary>The members value in a payload is checked again at approval with the rest: a stored list with a rule broken, or in a form that is not canonical, fails the recheck.</summary>
        [Fact]
        public void Canonicalize_TheStoredMembersAreRecheckedAtApproval()
        {
            var action = AIActionCatalog.Find("diocese", "CreateCommission")!;
            string good = AIActionMembers.Serialize([Row()]);

            var ok = AIActionRouter.Canonicalize(action, new Dictionary<string, string?> { ["name"] = "X", ["establishedOn"] = "2015-01-15", ["members"] = good }, _today);
            var future = AIActionRouter.Canonicalize(action, new Dictionary<string, string?> { ["name"] = "X", ["establishedOn"] = "2015-01-15", ["members"] = AIActionMembers.Serialize([Row(from: "2026-12-11")]) }, _today);
            var extra = AIActionRouter.Canonicalize(action, new Dictionary<string, string?> { ["name"] = "X", ["establishedOn"] = "2015-01-15", ["members"] = good.Replace("\"status\":1", "\"status\":1,\"extra\":true", StringComparison.Ordinal) }, _today);

            Assert.Empty(ok.Problems);
            Assert.Equal(good, ok.Values["members"]);
            Assert.NotEmpty(future.Problems);
            Assert.Equal(["members: not in the canonical form"], extra.Problems);
        }
    }
}
