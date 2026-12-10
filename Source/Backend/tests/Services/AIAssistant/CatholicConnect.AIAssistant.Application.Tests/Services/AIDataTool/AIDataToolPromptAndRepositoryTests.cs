namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for the fixed texts of the data answers (the data rule added to the first prompt block, the standard "could not look it up" text in both languages) and for the guard of the data tool repository: only the
    /// procedures of the registry can be run, and nothing reaches the database for any other name.
    /// </summary>
    public class AIDataToolPromptAndRepositoryTests
    {
        /// <summary>The data rule is added at the end of the instructions, after the portal rule and the concise line, with one space.</summary>
        [Fact]
        public void AddDataRule_AppendsRuleTenAtTheEnd()
        {
            string ordinary = AIChatPrompt.BuildInstructions(true, 120, AIChatLimits.DiocesePortal);

            string withRule = AIChatPrompt.AddDataRule(ordinary);

            Assert.StartsWith(ordinary, withRule, StringComparison.Ordinal);
            Assert.EndsWith(" " + AIDataToolPrompt.DataRule, withRule, StringComparison.Ordinal);
            Assert.StartsWith("(10) Data answers:", AIDataToolPrompt.DataRule, StringComparison.Ordinal);
            Assert.Contains("(9) You serve only the Diocese portal", withRule, StringComparison.Ordinal);
        }

        /// <summary>The ordinary instructions are not changed by the data answers (their text has no rule 10).</summary>
        [Fact]
        public void BuildInstructions_HasNoDataRule()
        {
            Assert.DoesNotContain("(10)", AIChatPrompt.BuildInstructions(true, 120, AIChatLimits.ParishPortal), StringComparison.Ordinal);
            Assert.DoesNotContain("(10)", AIChatPrompt.BuildInstructions(false, 120, AIChatLimits.DiocesePortal), StringComparison.Ordinal);
        }

        /// <summary>The data rule is one line (no line break that could start another instruction) and forbids personal contact details.</summary>
        [Fact]
        public void DataRule_IsOneLineAndForbidsContactDetails()
        {
            Assert.DoesNotContain('\n', AIDataToolPrompt.DataRule);
            Assert.Contains("never give an address, phone number or e-mail of a person", AIDataToolPrompt.DataRule, StringComparison.Ordinal);
            Assert.Contains("Never name a person who is not named in the tool result", AIDataToolPrompt.DataRule, StringComparison.Ordinal);
        }

        /// <summary>The standard lookup-failed text exists in English and Spanish, ends with a period, and is one of the texts the history leaves out.</summary>
        [Fact]
        public void DataLookupFailed_ExistsInBothLanguages()
        {
            string english = AIChatTexts.Get(AIChatText.DataLookupFailed, AIChatMessages.English);
            string spanish = AIChatTexts.Get(AIChatText.DataLookupFailed, AIChatMessages.Spanish);

            Assert.Equal(AIChatMessages.DataLookupFailedEn, english);
            Assert.Equal(AIChatMessages.DataLookupFailedEs, spanish);
            Assert.NotEqual(english, spanish);
            Assert.EndsWith(".", english, StringComparison.Ordinal);
            Assert.EndsWith(".", spanish, StringComparison.Ordinal);
            Assert.True(AIChatTexts.IsRefusalText(english));
            Assert.True(AIChatTexts.IsRefusalText(spanish));
        }

        /// <summary>The standard text itself passes the rule engine (it is shown to the user after the screen).</summary>
        [Fact]
        public void DataLookupFailed_PassesTheRuleEngine()
        {
            var context = new AIChatRuleContext { OwnDioceseId = 11, OwnParishId = 0, PublishedRoutes = ["/families"] };

            Assert.True(AIChatRuleEngine.ScreenReply(AIChatMessages.DataLookupFailedEn, context).IsAllowed);
            Assert.True(AIChatRuleEngine.ScreenReply(AIChatMessages.DataLookupFailedEs, context).IsAllowed);
        }

        // ---- the repository guard ----

        /// <summary>A handler that fails the test when it is called: the guard must stop the call before the database.</summary>
        private sealed class NoCallHandler: CatholicConnect.Persistence.Handlers.IDapperHandler
        {
            /// <summary>Fails the test: the database must not be called.</summary>
            /// <typeparam name="T">The row type.</typeparam>
            /// <param name="sql">The statement.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>Never returns.</returns>
            public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, System.Data.CommandType commandType = System.Data.CommandType.Text)
            {
                throw new InvalidOperationException(DatabaseCalled);
            }

            /// <summary>Fails the test: the database must not be called.</summary>
            /// <typeparam name="T">The row type.</typeparam>
            /// <param name="sql">The statement.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>Never returns.</returns>
            public Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, System.Data.CommandType commandType = System.Data.CommandType.Text)
            {
                throw new InvalidOperationException(DatabaseCalled);
            }

            /// <summary>Fails the test: the database must not be called.</summary>
            /// <typeparam name="T">The row type.</typeparam>
            /// <param name="sql">The statement.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>Never returns.</returns>
            public Task<T> QuerySingleAsync<T>(string sql, object? parameters = null, System.Data.CommandType commandType = System.Data.CommandType.Text)
            {
                throw new InvalidOperationException(DatabaseCalled);
            }

            /// <summary>Fails the test: the database must not be called.</summary>
            /// <typeparam name="T">The value type.</typeparam>
            /// <param name="sql">The statement.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>Never returns.</returns>
            public Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, System.Data.CommandType commandType = System.Data.CommandType.Text)
            {
                throw new InvalidOperationException(DatabaseCalled);
            }

            /// <summary>Fails the test: the database must not be called.</summary>
            /// <param name="sql">The statement.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>Never returns.</returns>
            public Task<int> ExecuteAsync(string sql, object? parameters = null, System.Data.CommandType commandType = System.Data.CommandType.Text)
            {
                throw new InvalidOperationException(DatabaseCalled);
            }

            /// <summary>Fails the test: the database must not be called.</summary>
            /// <typeparam name="TResult">The result type.</typeparam>
            /// <param name="sql">The statement.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="read">The reader of the result sets.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>Never returns.</returns>
            public Task<TResult> QueryMultipleAsync<TResult>(string sql, object? parameters, Func<Dapper.SqlMapper.GridReader, Task<TResult>> read, System.Data.CommandType commandType = System.Data.CommandType.Text)
            {
                throw new InvalidOperationException(DatabaseCalled);
            }
        }

        private const string DatabaseCalled = "the database must not be called";
        /// <summary>A procedure that is not a data tool (another procedure of the schema, a made-up name, a SQL fragment, an empty name) is refused with an ArgumentException before any database call.</summary>
        [Theory]
        [InlineData("AIAssistant.usp_Usage_Manage")]
        [InlineData("AIAssistant.usp_DataTool_Rights")]
        [InlineData("dbo.usp_Password_Encrypt")]
        [InlineData("AIAssistant.usp_DataTool_DioceseGetBishopMessage; DROP TABLE x")]
        [InlineData("aiassistant.usp_datatool_dioceseGetBishopMessage")]
        [InlineData("SELECT 1")]
        [InlineData("")]
        public async Task RunDataToolAsync_ProcedureNotInTheRegistry_IsRefusedBeforeTheDatabase(string procedure)
        {
            var repository = new CatholicConnect.AIAssistant.Infrastructure.Repositories.AIDataTool.AIDataToolRepository(new NoCallHandler());

            await Assert.ThrowsAsync<ArgumentException>(() => repository.RunDataToolAsync(new AIDataToolRunDTO { Procedure = procedure, DioceseId = 1, UserId = 1, RoleId = 1, Limit = 5 }));
        }

        /// <summary>A registered procedure passes the guard and reaches the handler (which here throws its own error).</summary>
        [Fact]
        public async Task RunDataToolAsync_RegisteredProcedure_ReachesTheHandler()
        {
            var repository = new CatholicConnect.AIAssistant.Infrastructure.Repositories.AIDataTool.AIDataToolRepository(new NoCallHandler());

            await Assert.ThrowsAsync<InvalidOperationException>(() => repository.RunDataToolAsync(new AIDataToolRunDTO { Procedure = StoredProcedure.DataToolDioceseGetBishopMessage, DioceseId = 1, UserId = 1, RoleId = 1, Limit = 5 }));
        }

        /// <summary>The whitelist holds exactly the 13 tool procedures, all in the AIAssistant schema with the usp_DataTool_ prefix.</summary>
        [Fact]
        public void DataToolProcedures_AreTheThirteenToolProcedures()
        {
            Assert.Equal(13, StoredProcedure.DataToolProcedures.Count);
            Assert.All(StoredProcedure.DataToolProcedures, name => Assert.StartsWith("AIAssistant.usp_DataTool_", name, StringComparison.Ordinal));
            Assert.DoesNotContain(StoredProcedure.DataToolRights, StoredProcedure.DataToolProcedures);
            Assert.DoesNotContain(StoredProcedure.DataToolAuditManage, StoredProcedure.DataToolProcedures);
        }
    }
}
