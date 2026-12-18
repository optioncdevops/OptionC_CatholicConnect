namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICfrSyncRepository: answers with the values a test sets and records what it was asked and which audit rows were written.
    /// </summary>
    public sealed class FakeCfrSyncRepository: ICfrSyncRepository
    {
        /// <summary>Gets or sets the counts answered by GetCfrSyncStatusAsync.</summary>
        public List<CfrSyncEntityCountResult> Counts { get; set; } = [];

        /// <summary>Gets or sets the page answered by GetCfrSyncListAsync.</summary>
        public PagedResult<CfrSyncListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the rows answered by GetCfrSyncAuditAsync.</summary>
        public List<CfrSyncAuditResult> History { get; set; } = [];

        /// <summary>Gets or sets the rows answered by GetCfrSyncSourceAsync for every query that is not the diocese read of a retry.</summary>
        public List<CfrSyncSourceResult> Source { get; set; } = [];

        /// <summary>Gets or sets the diocese rows answered to the read of one diocese (scope Row, type Diocese), by diocese id.</summary>
        public Dictionary<int, CfrSyncSourceResult> DioceseRows { get; } = [];

        /// <summary>Gets the source queries received, in order.</summary>
        public List<CfrSyncSourceQueryDTO> SourceQueries { get; } = [];

        /// <summary>Gets the audit rows written, in order.</summary>
        public List<CfrAuditDTO> AuditRows { get; } = [];

        /// <summary>Gets the kind received by the last status or list call.</summary>
        public CfrSyncKind? LastKind { get; private set; }

        /// <summary>Gets or sets a value indicating whether every read throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether the audit write throws.</summary>
        public bool AuditThrows { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured counts.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The configured counts.</returns>
        public Task<List<CfrSyncEntityCountResult>> GetCfrSyncStatusAsync(CfrSyncKind kind)
        {
            LastKind = kind;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Counts);
        }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CfrSyncListResult>> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query)
        {
            LastKind = kind;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured rows, or the diocese row of a diocese read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured rows.</returns>
        public Task<List<CfrSyncSourceResult>> GetCfrSyncSourceAsync(CfrSyncSourceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            SourceQueries.Add(query);
            if (query.Scope == CfrSyncScope.Row && query.EntityType == CfrSyncEntityType.Diocese)
            {
                return Task.FromResult(DioceseRows.TryGetValue(query.EntityId ?? 0, out var row) ? new List<CfrSyncSourceResult> { row } : []);
            }

            return Task.FromResult(Source);
        }

        /// <summary>Counts the call and returns the configured history.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured history.</returns>
        public Task<List<CfrSyncAuditResult>> GetCfrSyncAuditAsync(CfrSyncAuditQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(History);
        }

        /// <summary>Gets or sets the page answered by GetCfrSyncHistoryAsync.</summary>
        public PagedResult<CfrSyncAuditResult> HistoryPage { get; set; } = new();

        /// <summary>Gets the query received by the last GetCfrSyncHistoryAsync call.</summary>
        public CfrSyncHistoryQueryDTO? LastHistoryQuery { get; private set; }

        /// <summary>Records the query, counts the call and returns the configured history page.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured history page.</returns>
        public Task<PagedResult<CfrSyncAuditResult>> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query)
        {
            LastKind = kind;
            LastHistoryQuery = query;
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(HistoryPage);
        }

        /// <summary>Records the audit row.</summary>
        /// <param name="input">The audit row.</param>
        /// <returns>The row number.</returns>
        public Task<long> AddCfrSyncAuditAsync(CfrAuditDTO input)
        {
            Calls++;
            if (AuditThrows)
            {
                throw new InvalidOperationException("test");
            }

            AuditRows.Add(input);
            return Task.FromResult((long)AuditRows.Count);
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrDataSyncClient: a responder decides each answer; every call and its payload are recorded.
    /// </summary>
    public sealed class FakeCfrDataSyncClient: ICfrDataSyncClient
    {
        /// <summary>Gets or sets a value indicating whether the Diocese identity counts as configured.</summary>
        public bool DioceseConfigured { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the Parish identity counts as configured.</summary>
        public bool ParishConfigured { get; set; } = true;

        /// <summary>Gets or sets the function that answers a call from its kind (Diocese, Parish, User) and its payload; the default answers 201 Created.</summary>
        public Func<string, object, CfrDataSyncHttpResult> Responder { get; set; } = (_, _) => Created();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the calls made, in order: the kind and the payload.</summary>
        public List<(string Kind, object Payload)> SentCalls { get; } = [];

        /// <summary>Gets the identity kind of every user call, in order.</summary>
        public List<CfrSyncKind> Kinds { get; } = [];

        /// <summary>Gets the cancellation token of every call, in order.</summary>
        public List<CancellationToken> Tokens { get; } = [];

        /// <summary>Tells whether a kind counts as configured.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The flag of the kind.</returns>
        public bool IsConfigured(CfrSyncKind kind)
        {
            return kind == CfrSyncKind.Diocese ? DioceseConfigured : ParishConfigured;
        }

        /// <summary>A 201 Created answer.</summary>
        /// <returns>The answer.</returns>
        public static CfrDataSyncHttpResult Created()
        {
            return new CfrDataSyncHttpResult { Success = true, StatusCode = 201, Outcome = "Created" };
        }

        /// <summary>A refusal with a status, an error code and a body.</summary>
        /// <param name="status">The HTTP status.</param>
        /// <param name="code">The error code, or null.</param>
        /// <param name="body">The start of the body.</param>
        /// <returns>The answer.</returns>
        public static CfrDataSyncHttpResult Refused(int status, string? code, string body)
        {
            return new CfrDataSyncHttpResult { Success = false, StatusCode = status, ErrorCode = code, ErrorBody = body };
        }

        /// <summary>Not used by the services; throws.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>Nothing.</returns>
        public Task<CfrDataSyncHttpResult> SendAsync(CfrDataSyncRequest request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Records a diocese call and answers.</summary>
        /// <param name="body">The diocese.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The answer.</returns>
        public Task<CfrDataSyncHttpResult> UpsertDioceseAsync(CfrDioceseUpsertDTO body, CancellationToken cancellationToken = default)
        {
            return Answer("Diocese", body, cancellationToken);
        }

        /// <summary>Records a parish call and answers.</summary>
        /// <param name="body">The parish.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The answer.</returns>
        public Task<CfrDataSyncHttpResult> UpsertParishAsync(CfrParishUpsertDTO body, CancellationToken cancellationToken = default)
        {
            return Answer("Parish", body, cancellationToken);
        }

        /// <summary>Records a user call and answers.</summary>
        /// <param name="kind">The kind whose identity signs in.</param>
        /// <param name="body">The user.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The answer.</returns>
        public Task<CfrDataSyncHttpResult> UpsertUserAsync(CfrSyncKind kind, CfrUserUpsertDTO body, CancellationToken cancellationToken = default)
        {
            Kinds.Add(kind);
            return Answer("User", body, cancellationToken);
        }

        /// <summary>Records the call and answers or throws.</summary>
        /// <param name="kind">The kind of call.</param>
        /// <param name="payload">The payload.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The answer.</returns>
        public Task<CfrDataSyncHttpResult> Answer(string kind, object payload, CancellationToken cancellationToken = default)
        {
            SentCalls.Add((kind, payload));
            Tokens.Add(cancellationToken);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Responder(kind, payload));
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrPushService: records the batch it received and answers with the rows a test sets, or one synced row per received row.
    /// </summary>
    public sealed class FakeCfrPushService: ICfrPushService
    {
        /// <summary>Gets or sets the results answered by PushBatchAsync, or null to answer one Synced row per received row.</summary>
        public List<CfrSyncRowResult>? Results { get; set; }

        /// <summary>Gets the batch received by the last PushBatchAsync call.</summary>
        public CfrPushBatchDTO? Batch { get; private set; }

        /// <summary>Gets the number of PushBatchAsync calls.</summary>
        public int BatchCalls { get; private set; }

        /// <summary>Gets the cancellation token received by the last PushBatchAsync call.</summary>
        public CancellationToken BatchToken { get; private set; }

        /// <summary>Gets or sets a value indicating whether PushBatchAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Records the batch and answers.</summary>
        /// <param name="batch">The batch.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The results.</returns>
        public Task<List<CfrSyncRowResult>> PushBatchAsync(CfrPushBatchDTO batch, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(batch);
            BatchCalls++;
            BatchToken = cancellationToken;
            Batch = batch;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Results ?? [.. batch.Rows.Select(row => new CfrSyncRowResult { EntityType = row.EntityType, EntityId = row.EntityId, Status = CfrSyncConstants.StatusSynced })]);
        }

        /// <summary>Not used by the service under test; throws.</summary>
        /// <param name="input">The input.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>Nothing.</returns>
        public Task<CfrSyncRowResult> PushRowAsync(CfrPushRowDTO input, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// A logger that keeps every formatted message and the text of every exception, so a test can prove that a password was never logged.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class CapturingLogger<T>: ILogger<T>
    {
        /// <summary>Gets everything that was logged: each message followed by its exception text.</summary>
        public List<string> Entries { get; } = [];

        /// <summary>Not used; scopes are ignored.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="state">The state.</param>
        /// <returns>Nothing.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>Gets a value indicating whether a level is enabled; every level is.</summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>True.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Keeps the message and the exception.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event id.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add(formatter(state, exception) + " " + exception);
        }
    }

    /// <summary>
    /// Builders of the source rows the CFR sync tests use (the shape of ParishAcutis.usp_CfrSync_Manage ActionId 3).
    /// </summary>
    public static class CfrSyncRows
    {
        /// <summary>The password every administrator row of the tests carries; a test proves it never leaves the push.</summary>
        public const string Password = "S3cret!Pw";

        /// <summary>A diocese row.</summary>
        /// <param name="id">The diocese id.</param>
        /// <returns>The row.</returns>
        public static CfrSyncSourceResult Diocese(int id)
        {
            return new CfrSyncSourceResult { Stage = (int)CfrSyncStage.Diocese, EntityType = "Diocese", EntityId = id, OrgId = id, DioceseId = id, Identifier = id.ToString(CultureInfo.InvariantCulture), DisplayName = "Diocese " + id, Name = "Diocese " + id, Code = "D" + id };
        }

        /// <summary>A main parish row.</summary>
        /// <param name="id">The parish id.</param>
        /// <param name="dioceseId">The diocese id.</param>
        /// <returns>The row.</returns>
        public static CfrSyncSourceResult Parish(int id, int dioceseId)
        {
            return new CfrSyncSourceResult { Stage = (int)CfrSyncStage.Parish, EntityType = "Parish", EntityId = id, OrgId = id, DioceseId = dioceseId, Identifier = id.ToString(CultureInfo.InvariantCulture), DisplayName = "Parish " + id, Name = "Parish " + id };
        }

        /// <summary>A mission parish row.</summary>
        /// <param name="id">The mission id.</param>
        /// <param name="mainParishId">The main parish id.</param>
        /// <param name="dioceseId">The diocese id.</param>
        /// <returns>The row.</returns>
        public static CfrSyncSourceResult Mission(int id, int mainParishId, int dioceseId)
        {
            return new CfrSyncSourceResult { Stage = (int)CfrSyncStage.Mission, EntityType = "Mission", EntityId = id, OrgId = id, DioceseId = dioceseId, MainParishId = mainParishId, Identifier = id.ToString(CultureInfo.InvariantCulture), DisplayName = "Mission " + id, Name = "Mission " + id };
        }

        /// <summary>The administrator of a diocese.</summary>
        /// <param name="userId">The account id.</param>
        /// <param name="dioceseId">The diocese the user administers.</param>
        /// <returns>The row.</returns>
        public static CfrSyncSourceResult DioceseUser(int userId, int dioceseId)
        {
            return new CfrSyncSourceResult
            {
                Stage = (int)CfrSyncStage.DioceseUser,
                EntityType = "DioceseUser",
                EntityId = userId,
                OrgId = dioceseId,
                DioceseId = dioceseId,
                Identifier = userId.ToString(CultureInfo.InvariantCulture),
                DisplayName = "First Last",
                Email = "admin" + userId + "@example.org",
                FirstName = "First",
                LastName = "Last",
                IsActive = true,
                IsLocked = false,
                Password = Password,
                ParentState = 1
            };
        }

        /// <summary>The administrator of a parish or of a mission.</summary>
        /// <param name="userId">The account id.</param>
        /// <param name="parishId">The parish (or mission) the user administers.</param>
        /// <param name="dioceseId">The diocese.</param>
        /// <param name="mainParishId">The main parish when the user administers a mission, else null.</param>
        /// <returns>The row.</returns>
        public static CfrSyncSourceResult ParishUser(int userId, int parishId, int dioceseId, int? mainParishId = null)
        {
            return new CfrSyncSourceResult
            {
                Stage = (int)CfrSyncStage.ParishUser,
                EntityType = "ParishUser",
                EntityId = userId,
                OrgId = parishId,
                DioceseId = dioceseId,
                MainParishId = mainParishId,
                Identifier = userId.ToString(CultureInfo.InvariantCulture),
                DisplayName = "First Last",
                Email = "admin" + userId + "@example.org",
                FirstName = "First",
                LastName = "Last",
                IsActive = true,
                IsLocked = false,
                Password = Password,
                ParentState = 1
            };
        }
    }
}
