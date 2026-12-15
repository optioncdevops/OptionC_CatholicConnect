namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for <see cref="AIDataToolService"/>: the scope of every read comes from the token, a tool is offered only for a Read right (and fails closed), the limit, the period and the timeout, a denial and a failure
    /// are results with no data, and neither the log nor the audit row ever holds the data, an argument or a name.
    /// </summary>
    public class AIDataToolServiceTests
    {
        private readonly FakeAIDataToolRepository _repository = new();
        private readonly CapturingLogger<AIDataToolService> _logger = new();

        private AIDataToolService Service(UserContextData? user = null, AIChatSetting? setting = null)
        {
            return new AIDataToolService(_repository, user ?? ChatTestData.DioceseUser(), Options.Create(setting ?? new AIChatSetting()), _logger);
        }

        private static AIDataToolDefinition Tool(string portal, string code)
        {
            return AIDataToolCatalog.ForPortal(portal).Single(tool => tool.Code == code);
        }

        private static AIDataToolResult Rows(params string[] labels)
        {
            return new AIDataToolResult { Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = labels.Length }, Rows = [.. labels.Select(label => new AIDataToolRowResult { Label = label, Detail = "Secret detail of " + label })] };
        }

        // ---- the offer ----

        /// <summary>The right check is asked once, with the scope of the token, the portal and the features of the portal's tools; the offer is the tools the readable features open.</summary>
        [Fact]
        public async Task GetOfferedToolsAsync_Diocese_UsesTheTokenScopeAndTheCatalogFeatures()
        {
            _repository.ReadableFeatures = [1];
            var user = ChatTestData.DioceseUser();

            var offered = await Service(user).GetOfferedToolsAsync(AIChatLimits.DiocesePortal);

            Assert.Equal(["GetBishopMessage", "GetDioceseOverview"], offered.Select(tool => tool.Code));
            var asked = Assert.Single(_repository.RightsRequests);
            Assert.Equal(AIChatLimits.DiocesePortal, asked.PortalCode);
            Assert.Equal(user.DioceseId, asked.DioceseId);
            Assert.Equal(0, asked.ParishId);
            Assert.Equal(user.UserId, asked.UserId);
            Assert.Equal(user.RoleId, asked.RoleId);
            Assert.Equal("1,5,6,10,14,15,16,17,43,60", asked.FeatureIds);
        }

        /// <summary>On the Parish portal the parish of the token is sent, and the features are the Parish ones.</summary>
        [Fact]
        public async Task GetOfferedToolsAsync_Parish_SendsTheParish()
        {
            _repository.ReadableFeatures = [7, 57];
            var user = ChatTestData.ParishUser();

            var offered = await Service(user).GetOfferedToolsAsync(AIChatLimits.ParishPortal);

            Assert.Equal(["GetMassSchedule", "GetStaffList"], offered.Select(tool => tool.Code));
            var asked = Assert.Single(_repository.RightsRequests);
            Assert.Equal(ChatTestData.ParishId, asked.ParishId);
            Assert.Equal("1,7,21,57,72,73,74,91,115", asked.FeatureIds);
        }

        /// <summary>A role with no Read right is offered nothing.</summary>
        [Fact]
        public async Task GetOfferedToolsAsync_NoRight_OffersNothing()
        {
            _repository.ReadableFeatures = [];

            Assert.Empty(await Service().GetOfferedToolsAsync(AIChatLimits.DiocesePortal));
        }

        /// <summary>A failing right read fails closed: no tool, a logged error, no exception.</summary>
        [Fact]
        public async Task GetOfferedToolsAsync_ReadFails_FailsClosed()
        {
            _repository.RightsThrow = true;
            _repository.ReadableFeatures = [1, 5];

            var offered = await Service().GetOfferedToolsAsync(AIChatLimits.DiocesePortal);

            Assert.Empty(offered);
            Assert.Contains(_logger.Entries, entry => entry.Contains("Reading the data tool rights failed", StringComparison.Ordinal));
        }

        /// <summary>An incomplete token (no user, no role, no diocese, or a parish portal with no parish) makes no database call and offers nothing.</summary>
        [Theory]
        [InlineData(0, 2, 11, 22, AIChatLimits.ParishPortal)]
        [InlineData(31, 0, 11, 22, AIChatLimits.ParishPortal)]
        [InlineData(31, 2, 0, 22, AIChatLimits.ParishPortal)]
        [InlineData(31, 2, 11, 0, AIChatLimits.ParishPortal)]
        [InlineData(0, 2, 11, 0, AIChatLimits.DiocesePortal)]
        [InlineData(32, 0, 11, 0, AIChatLimits.DiocesePortal)]
        [InlineData(32, 2, 0, 0, AIChatLimits.DiocesePortal)]
        public async Task GetOfferedToolsAsync_IncompleteToken_NoCallNoTool(int userId, int roleId, int dioceseId, int parishId, string portal)
        {
            _repository.ReadableFeatures = [1, 5, 6, 7, 21];
            var user = new UserContextData { UserId = userId, RoleId = roleId, DioceseId = dioceseId, ParishId = parishId, Portal = portal };

            Assert.Empty(await Service(user).GetOfferedToolsAsync(portal));
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>An unknown portal makes no database call and offers nothing.</summary>
        [Fact]
        public async Task GetOfferedToolsAsync_UnknownPortal_NoCallNoTool()
        {
            Assert.Empty(await Service().GetOfferedToolsAsync("congregation"));
            Assert.Empty(_repository.RightsRequests);
        }

        // ---- running a tool ----

        /// <summary>A run uses the diocese, parish, user and role of the TOKEN, the procedure of the tool, the period and the limit; there is no way for the request to change the scope.</summary>
        [Fact]
        public async Task RunToolAsync_UsesTheTokenScope()
        {
            _repository.Result = Rows("A", "B");
            var user = ChatTestData.ParishUser();
            var request = new AIDataToolRequest { Tool = Tool(AIChatLimits.ParishPortal, "GetMemberBirthdays"), Period = "week", Limit = 5 };

            var run = await Service(user).RunToolAsync(AIChatLimits.ParishPortal, request);

            Assert.Equal(AIDataToolRunStatus.Success, run.Status);
            Assert.Equal(2, run.Result!.Rows.Count);
            var sent = Assert.Single(_repository.Runs);
            Assert.Equal(user.DioceseId, sent.DioceseId);
            Assert.Equal(user.ParishId, sent.ParishId);
            Assert.Equal(user.UserId, sent.UserId);
            Assert.Equal(user.RoleId, sent.RoleId);
            Assert.Equal(StoredProcedure.DataToolParishGetMemberBirthdays, sent.Procedure);
            Assert.Equal("week", sent.Period);
            Assert.Equal(5, sent.Limit);
            Assert.Null(sent.Search);
        }

        /// <summary>On the Diocese portal the parish id sent is 0 even if the token carried one.</summary>
        [Fact]
        public async Task RunToolAsync_Diocese_SendsNoParish()
        {
            var user = ChatTestData.DioceseUser();
            user.ParishId = 77;

            await Service(user).RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "GetBishopMessage") });

            Assert.Equal(0, Assert.Single(_repository.Runs).ParishId);
        }

        /// <summary>No period uses the default of the tool; no limit uses the setting; a limit above the setting is lowered to it.</summary>
        [Fact]
        public async Task RunToolAsync_DefaultsAndTheRowCap()
        {
            var setting = new AIChatSetting { DataToolMaxRows = 8 };
            var tool = Tool(AIChatLimits.DiocesePortal, "GetBirthdays");

            await Service(setting: setting).RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = tool });
            await Service(setting: setting).RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = tool, Limit = 50 });
            await Service(setting: setting).RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = tool, Limit = 3 });

            Assert.Equal([8, 8, 3], _repository.Runs.Select(run => run.Limit));
            Assert.All(_repository.Runs, run => Assert.Equal("month", run.Period));
        }

        /// <summary>The search text of a tool is sent as the validated value.</summary>
        [Fact]
        public async Task RunToolAsync_SendsTheSearch()
        {
            await Service().RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "FindParish"), Search = "St Mary" });

            Assert.Equal("St Mary", Assert.Single(_repository.Runs).Search);
        }

        /// <summary>The procedure answers Denied (the right is checked again there): the run is Denied and carries no data.</summary>
        [Fact]
        public async Task RunToolAsync_ProcedureDenies_IsDeniedWithNoData()
        {
            _repository.Result = new AIDataToolResult { Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Denied, TotalCount = 5 }, Rows = [new AIDataToolRowResult { Label = "must not pass" }] };

            var run = await Service().RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "GetBishopMessage") });

            Assert.Equal(AIDataToolRunStatus.Denied, run.Status);
            Assert.Null(run.Result);
        }

        /// <summary>An unknown outcome of the procedure is an error with no data.</summary>
        [Fact]
        public async Task RunToolAsync_UnknownOutcome_IsErrorWithNoData()
        {
            _repository.Result = new AIDataToolResult { Header = new AIDataToolHeaderResult { Outcome = 9 }, Rows = [new AIDataToolRowResult { Label = "x" }] };

            var run = await Service().RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "GetBishopMessage") });

            Assert.Equal(AIDataToolRunStatus.Error, run.Status);
            Assert.Null(run.Result);
        }

        /// <summary>A failing read is an Error result (not an exception) with no data.</summary>
        [Fact]
        public async Task RunToolAsync_ReadFails_IsError()
        {
            _repository.RunThrows = true;

            var run = await Service().RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "GetBishopMessage") });

            Assert.Equal(AIDataToolRunStatus.Error, run.Status);
            Assert.Null(run.Result);
            Assert.Contains(_logger.Entries, entry => entry.Contains("GetBishopMessage failed", StringComparison.Ordinal));
        }

        /// <summary>A tool that takes longer than DataToolTimeoutSeconds is answered as an Error result.</summary>
        [Fact]
        public async Task RunToolAsync_Timeout_IsError()
        {
            _repository.RunDelay = TimeSpan.FromSeconds(5);
            _repository.Result = Rows("late");

            var run = await Service(setting: new AIChatSetting { DataToolTimeoutSeconds = 1 }).RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "GetBishopMessage") });

            Assert.Equal(AIDataToolRunStatus.Error, run.Status);
            Assert.Null(run.Result);
        }

        /// <summary>A tool of the other portal is Denied with no database call, whatever the request says.</summary>
        [Fact]
        public async Task RunToolAsync_ToolOfAnotherPortal_IsDeniedWithNoCall()
        {
            var run = await Service(ChatTestData.DioceseUser()).RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.ParishPortal, "GetPastorMessage") });

            Assert.Equal(AIDataToolRunStatus.Denied, run.Status);
            Assert.Empty(_repository.Runs);
        }

        /// <summary>An incomplete token is Denied with no database call.</summary>
        [Fact]
        public async Task RunToolAsync_IncompleteToken_IsDeniedWithNoCall()
        {
            var user = ChatTestData.ParishUser();
            user.RoleId = 0;

            var run = await Service(user).RunToolAsync(AIChatLimits.ParishPortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.ParishPortal, "GetPastorMessage") });

            Assert.Equal(AIDataToolRunStatus.Denied, run.Status);
            Assert.Empty(_repository.Runs);
        }

        /// <summary>The log of a run holds the tool code, the outcome, the rows and the duration, never the data, a label, a detail or the search text.</summary>
        [Fact]
        public async Task RunToolAsync_LogsNoData()
        {
            _repository.Result = Rows("Peter Pastor", "Anna Assoc");

            await Service().RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "FindParish"), Search = "Springfield Cathedral" });

            string log = string.Join('\n', _logger.Entries);
            Assert.Contains("FindParish", log, StringComparison.Ordinal);
            Assert.DoesNotContain("Peter", log, StringComparison.Ordinal);
            Assert.DoesNotContain("Anna", log, StringComparison.Ordinal);
            Assert.DoesNotContain("Secret detail", log, StringComparison.Ordinal);
            Assert.DoesNotContain("Springfield", log, StringComparison.Ordinal);
        }

        /// <summary>A failing run logs the tool and the user but not the search text or any data.</summary>
        [Fact]
        public async Task RunToolAsync_FailureLog_HoldsNoArgument()
        {
            _repository.RunThrows = true;

            await Service().RunToolAsync(AIChatLimits.DiocesePortal, new AIDataToolRequest { Tool = Tool(AIChatLimits.DiocesePortal, "FindParish"), Search = "Springfield Cathedral" });

            Assert.DoesNotContain("Springfield", string.Join('\n', _logger.Entries), StringComparison.Ordinal);
        }

        // ---- the audit ----

        /// <summary>One audit row per run: the account and conversation of the chat, the user of the TOKEN, the code, the outcome number, the rows and the duration. The row type has no place for data.</summary>
        [Fact]
        public async Task RecordRunsAsync_WritesOneRowPerRunWithTheTokenUser()
        {
            var user = ChatTestData.DioceseUser();

            await Service(user).RecordRunsAsync(new AIDataToolAuditRequest
            {
                AccountId = 5,
                Portal = AIChatLimits.DiocesePortal,
                ConversationId = 500,
                Runs =
                [
                    new AIDataToolRunRecord { ToolCode = "GetBirthdays", Status = AIDataToolRunStatus.Success, ResultRows = 4, DurationMs = 12 },
                    new AIDataToolRunRecord { ToolCode = "FindParish", Status = AIDataToolRunStatus.Denied, ResultRows = 0, DurationMs = 3 },
                    new AIDataToolRunRecord { ToolCode = "GetBishopMessage", Status = AIDataToolRunStatus.Error, ResultRows = 0, DurationMs = 9 }
                ]
            });

            Assert.Equal(3, _repository.Audits.Count);
            Assert.All(_repository.Audits, audit =>
            {
                Assert.Equal(5, audit.AccountId);
                Assert.Equal(user.UserId, audit.UserId);
                Assert.Equal(AIChatLimits.DiocesePortal, audit.PortalCode);
                Assert.Equal(500, audit.ConversationId);
            });
            Assert.Equal([1, 2, 3], _repository.Audits.Select(audit => audit.Outcome));
            Assert.Equal(["GetBirthdays", "FindParish", "GetBishopMessage"], _repository.Audits.Select(audit => audit.ToolCode));
            Assert.Equal([4, 0, 0], _repository.Audits.Select(audit => audit.ResultRows));
        }

        /// <summary>The audit DTO has only ids, codes and counts: no property can hold a name, an argument or the data.</summary>
        [Fact]
        public void AuditDto_HasNoPlaceForData()
        {
            var names = typeof(AIDataToolAuditDTO).GetProperties().Select(property => property.Name).Order();

            Assert.Equal(["AccountId", "ConversationId", "DurationMs", "Outcome", "PortalCode", "ResultRows", "ToolCode", "UserId"], names);
            Assert.DoesNotContain(typeof(AIDataToolAuditDTO).GetProperties(), property => property.PropertyType == typeof(AIDataToolResult) || property.PropertyType == typeof(List<AIDataToolRowResult>));
        }

        /// <summary>The audit outcome numbers equal the numbers the SQL table accepts (1 success, 2 denied, 3 error).</summary>
        [Fact]
        public void RunStatus_NumbersAreTheAuditOutcomes()
        {
            Assert.Equal(AIDataToolRequestLimits.OutcomeSuccess, (int)AIDataToolRunStatus.Success);
            Assert.Equal(AIDataToolRequestLimits.OutcomeDenied, (int)AIDataToolRunStatus.Denied);
            Assert.Equal(AIDataToolRequestLimits.OutcomeError, (int)AIDataToolRunStatus.Error);
        }

        /// <summary>A failing audit write is logged, the other rows are still written and nothing is thrown.</summary>
        [Fact]
        public async Task RecordRunsAsync_WriteFails_LogsAndGoesOn()
        {
            _repository.AuditThrows = true;

            await Service().RecordRunsAsync(new AIDataToolAuditRequest
            {
                AccountId = 5,
                Portal = AIChatLimits.DiocesePortal,
                Runs = [new AIDataToolRunRecord { ToolCode = "GetBirthdays", Status = AIDataToolRunStatus.Success }, new AIDataToolRunRecord { ToolCode = "FindParish", Status = AIDataToolRunStatus.Success }]
            });

            Assert.Equal(2, _repository.Audits.Count);
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Contains("audit row of AI data tool", StringComparison.Ordinal)));
        }
    }
}
