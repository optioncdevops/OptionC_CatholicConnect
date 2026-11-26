namespace CatholicConnect.Report.Application.Tests.Repositories.Report
{
    /// <summary>
    /// Tests for <see cref="ReportRepository"/>: the database decides the handler, the scope parameter and @MaxRows are always added from the query,
    /// the declared values are passed by name, and a value named like an engine parameter is refused before anything runs.
    /// </summary>
    public sealed class ReportRepositoryTests
    {
        /// <summary>
        /// Hand-written fake of IEDDapperHandler (and so IDapperHandler) that records the procedure, parameters and command type of each query.
        /// </summary>
        private sealed class RecordingDapperHandler: IEDDapperHandler
        {
            /// <summary>Gets the procedures run, in order.</summary>
            public List<string> Procedures { get; } = [];

            /// <summary>Gets the parameters of the last query.</summary>
            public DynamicParameters? LastParameters { get; private set; }

            /// <summary>Gets the command type of the last query.</summary>
            public CommandType LastCommandType { get; private set; }

            /// <summary>
            /// Records the query and returns no row.
            /// </summary>
            /// <typeparam name="T">Row type.</typeparam>
            /// <param name="sql">Procedure name.</param>
            /// <param name="parameters">The parameters.</param>
            /// <param name="commandType">The command type.</param>
            /// <returns>No row.</returns>
            public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
            {
                Procedures.Add(sql);
                LastParameters = parameters as DynamicParameters;
                LastCommandType = commandType;
                return Task.FromResult(Enumerable.Empty<T>());
            }

            /// <summary>Not used by the report repository.</summary>
            /// <typeparam name="T">Row type.</typeparam>
            /// <param name="sql">Unused.</param>
            /// <param name="parameters">Unused.</param>
            /// <param name="commandType">Unused.</param>
            /// <returns>Never returns.</returns>
            public Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the report repository.</summary>
            /// <typeparam name="T">Row type.</typeparam>
            /// <param name="sql">Unused.</param>
            /// <param name="parameters">Unused.</param>
            /// <param name="commandType">Unused.</param>
            /// <returns>Never returns.</returns>
            public Task<T> QuerySingleAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the report repository.</summary>
            /// <typeparam name="T">Value type.</typeparam>
            /// <param name="sql">Unused.</param>
            /// <param name="parameters">Unused.</param>
            /// <param name="commandType">Unused.</param>
            /// <returns>Never returns.</returns>
            public Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the report repository.</summary>
            /// <param name="sql">Unused.</param>
            /// <param name="parameters">Unused.</param>
            /// <param name="commandType">Unused.</param>
            /// <returns>Never returns.</returns>
            public Task<int> ExecuteAsync(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the report repository.</summary>
            /// <typeparam name="TResult">Result type.</typeparam>
            /// <param name="sql">Unused.</param>
            /// <param name="parameters">Unused.</param>
            /// <param name="read">Unused.</param>
            /// <param name="commandType">Unused.</param>
            /// <returns>Never returns.</returns>
            public Task<TResult> QueryMultipleAsync<TResult>(string sql, object? parameters, Func<SqlMapper.GridReader, Task<TResult>> read, CommandType commandType = CommandType.Text)
            {
                throw new NotSupportedException();
            }
        }

        private readonly RecordingDapperHandler _parishDatabase = new();
        private readonly RecordingDapperHandler _eventDonorDatabase = new();

        private ReportRepository Repository()
        {
            return new ReportRepository(_parishDatabase, _eventDonorDatabase);
        }

        private static ReportDataQuery Query(ReportScope scope, ReportDatabase database)
        {
            return new ReportDataQuery { Database = database, Procedure = "Report.usp_Test_Get", Scope = scope, ScopeId = 15, MaxRows = 101, Values = new Dictionary<string, object?> { ["FromDate"] = new DateTime(2026, 1, 31), ["Search"] = null } };
        }

        [Theory]
        [InlineData(ReportScope.Diocese, "@DioceseId")]
        [InlineData(ReportScope.Parish, "@ParishId")]
        [InlineData(ReportScope.Organization, "@OrganizationId")]
        public async Task GetReportRowsAsync_AnyScope_AddsTheScopeParameterAndTheRowCap(ReportScope scope, string scopeParameter)
        {
            await Repository().GetReportRowsAsync<TestRow>(Query(scope, ReportDatabase.Parish));

            var parameters = _parishDatabase.LastParameters!;
            Assert.Equal(15, parameters.Get<int>(scopeParameter));
            Assert.Equal(101, parameters.Get<int>(Params.Report.MaxRows));
            Assert.Equal(new DateTime(2026, 1, 31), parameters.Get<DateTime>("FromDate"));
            Assert.Equal(4, parameters.ParameterNames.Count());
            Assert.Equal(CommandType.StoredProcedure, _parishDatabase.LastCommandType);
        }

        [Fact]
        public async Task GetReportRowsAsync_EventDonorDatabase_RunsOnTheSecondHandler()
        {
            await Repository().GetReportRowsAsync<TestRow>(Query(ReportScope.Organization, ReportDatabase.EventDonor));

            Assert.Equal(["Report.usp_Test_Get"], _eventDonorDatabase.Procedures);
            Assert.Empty(_parishDatabase.Procedures);
        }

        [Theory]
        [InlineData("ParishId")]
        [InlineData("@dioceseid")]
        [InlineData("OrganizationID")]
        [InlineData("maxrows")]
        public async Task GetReportRowsAsync_ValueNamedLikeAnEngineParameter_ThrowsBeforeRunning(string name)
        {
            var query = Query(ReportScope.Parish, ReportDatabase.Parish);
            query.Values = new Dictionary<string, object?> { [name] = 999 };

            await Assert.ThrowsAsync<InvalidOperationException>(() => Repository().GetReportRowsAsync<TestRow>(query));
            Assert.Empty(_parishDatabase.Procedures);
        }

        [Fact]
        public async Task GetReportRowsAsync_UnknownDatabase_Throws()
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Repository().GetReportRowsAsync<TestRow>(Query(ReportScope.Parish, (ReportDatabase)9)));
        }
    }
}
