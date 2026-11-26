namespace CatholicConnect.Report.Application.Tests.Services
{
    /// <summary>
    /// One row of the test report.
    /// </summary>
    public sealed class TestRow
    {
        /// <summary>Gets or sets the name shown in the first column.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount shown in the second column.</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// A report definition used only by the tests: a parish-scoped tabular report with one required date and one optional text parameter, laid out
    /// with TabularReportBuilder. Its key, scope and formats can be changed per test.
    /// </summary>
    public sealed class TestReportDefinition: ReportDefinition<TestRow>
    {
        /// <summary>Gets or sets the key of the report.</summary>
        public string TestKey { get; set; } = "Test.Parish";

        /// <summary>Gets or sets the scope of the report.</summary>
        public ReportScope TestScope { get; set; } = ReportScope.Parish;

        /// <summary>Gets the key of the report (TestKey).</summary>
        public override string Key => TestKey;

        /// <summary>Gets the title of the report.</summary>
        public override string Title => "Test Parish Report";

        /// <summary>Gets the scope of the report (TestScope).</summary>
        public override ReportScope Scope => TestScope;

        /// <summary>Gets the formats of the report: PDF and CSV only.</summary>
        public override IReadOnlyList<ReportFormat> Formats { get; } = [ReportFormat.Pdf, ReportFormat.Csv];

        /// <summary>Gets the parameters: FromDate (required date) and Search (optional text, at most 10 characters).</summary>
        public override IReadOnlyList<ReportParameterResult> Parameters { get; } =
        [
            new ReportParameterResult { Name = "FromDate", Label = "From Date", Type = ReportParameterType.Date, Required = true },
            new ReportParameterResult { Name = "Search", Label = "Search", Type = ReportParameterType.Text, MaxLength = 10 }
        ];

        /// <summary>Gets the database of the report: the Event / Donor database.</summary>
        protected override ReportDatabase Database => ReportDatabase.EventDonor;

        /// <summary>Gets the procedure of the report (a test name; nothing runs it).</summary>
        protected override string Procedure => "Report.usp_Test_Get";

        /// <summary>
        /// Lays out the rows as a two-column table.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="rows">The rows.</param>
        /// <returns>The report.</returns>
        protected override XtraReport CreateReport(ReportRequestContext context, List<TestRow> rows)
        {
            var layout = new TabularReportLayout { Title = Title, Columns = [new TabularColumn { Caption = "Name", FieldName = nameof(TestRow.Name), Width = 3f }, new TabularColumn { Caption = "Amount", FieldName = nameof(TestRow.Amount), TextFormat = "{0:N2}" }] };
            return TabularReportBuilder.Build(layout, context, rows);
        }
    }

    /// <summary>
    /// Hand-written fake of IReportRepository: records the query and returns the rows the test set, or throws.
    /// </summary>
    public sealed class FakeReportRepository: IReportRepository
    {
        /// <summary>Gets or sets the rows returned.</summary>
        public List<TestRow> Rows { get; set; } = [new TestRow { Name = "St. Mary", Amount = 12.5m }, new TestRow { Name = "St. Joseph", Amount = 7m }];

        /// <summary>Gets or sets the exception thrown instead of answering, or null.</summary>
        public Exception? Throw { get; set; }

        /// <summary>Gets the queries received, in order.</summary>
        public List<ReportDataQuery> Queries { get; } = [];

        /// <summary>
        /// Records the query and returns the rows (as TRow) or throws.
        /// </summary>
        /// <typeparam name="TRow">The row class; TestRow in these tests.</typeparam>
        /// <param name="query">The query.</param>
        /// <returns>The rows.</returns>
        public Task<List<TRow>> GetReportRowsAsync<TRow>(ReportDataQuery query)
        {
            Queries.Add(query);
            if (Throw is not null)
            {
                throw Throw;
            }

            return Task.FromResult(Rows.Cast<TRow>().ToList());
        }
    }

    /// <summary>
    /// Hand-written fake of IReportRenderer: records the request and returns a small file without exporting anything.
    /// </summary>
    public sealed class FakeReportRenderer: IReportRenderer
    {
        /// <summary>Gets the requests received, in order.</summary>
        public List<ReportRenderRequest> Requests { get; } = [];

        /// <summary>
        /// Records the request and returns a three-byte file named like the request.
        /// </summary>
        /// <param name="request">The render request.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>The file.</returns>
        public Task<FileDownloadResult> RenderAsync(ReportRenderRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            Requests.Add(request);
            return Task.FromResult(new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/pdf", FileName = request.FileName });
        }
    }

    /// <summary>
    /// One entry written to a RecordingLogger.
    /// </summary>
    /// <param name="Level">Log level of the entry.</param>
    /// <param name="Message">The formatted message text.</param>
    /// <param name="Exception">The attached exception, or null.</param>
    public sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

    /// <summary>
    /// Test double for ILogger that keeps every entry so a test can assert on level, text and exception.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class RecordingLogger<T>: ILogger<T>
    {
        /// <summary>Gets the entries written so far, in order.</summary>
        public List<LogEntry> Entries { get; } = [];

        /// <summary>
        /// Starts a logical scope; this logger keeps none.
        /// </summary>
        /// <typeparam name="TState">Type of the scope state.</typeparam>
        /// <param name="state">The scope state, ignored.</param>
        /// <returns>Always null.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>
        /// Reports whether a level is enabled; every level is.
        /// </summary>
        /// <param name="logLevel">Level being checked.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>
        /// Records one log call.
        /// </summary>
        /// <typeparam name="TState">Type of the log state.</typeparam>
        /// <param name="logLevel">Level of the entry.</param>
        /// <param name="eventId">Event id, ignored.</param>
        /// <param name="state">State passed to the formatter.</param>
        /// <param name="exception">Exception of the entry, or null.</param>
        /// <param name="formatter">Builds the message.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
        }
    }

    /// <summary>
    /// Builders of the signed-in user contexts used by the tests.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>
        /// Builds an active signed-in user with the given scope claims.
        /// </summary>
        /// <param name="dioceseId">DioceseId claim (0 for none).</param>
        /// <param name="parishId">ParishId claim (0 for none).</param>
        /// <param name="organizationId">OrganizationId claim (0 for none).</param>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn(int dioceseId, int parishId, int organizationId)
        {
            return new UserContextData { UserId = 7, DioceseId = dioceseId, ParishId = parishId, OrganizationId = organizationId, RoleId = 2, UserDetails = [new UserDetails { UserId = 7, UserName = "jdoe", FirstName = "John", LastName = "Doe", RoleId = 2, IsActive = true }] };
        }
    }
}
