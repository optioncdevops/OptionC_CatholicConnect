namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// The shared recording of the hand-written pastor message and announcement repository fakes: a throw switch and a record of the calls.
    /// </summary>
    public abstract class AnnouncementRepositoryFake
    {
        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IPastorMessageRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakePastorMessageRepository: AnnouncementRepositoryFake, IPastorMessageRepository
    {
        /// <summary>Gets or sets the message answered by GetAsync, or null when the parish has saved none.</summary>
        public PastorMessageResult? Message { get; set; } = new() { Message = "Peace be with you.", ChangedAt = new DateTime(2026, 11, 10, 8, 30, 0, DateTimeKind.Utc) };

        /// <summary>Gets or sets the outcome answered by SaveAsync.</summary>
        public PastorMessageSaveResult Outcome { get; set; } = new() { Result = (int)PastorMessageSaveStatus.Done };

        /// <summary>Records the call and returns the configured message.</summary>
        /// <returns>The configured message.</returns>
        public Task<PastorMessageResult?> GetAsync()
        {
            return Answer(nameof(GetAsync), null, Message);
        }

        /// <summary>Records the message and returns the configured outcome.</summary>
        /// <param name="input">The message.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PastorMessageSaveResult> SaveAsync(PastorMessageDTO input)
        {
            return Answer(nameof(SaveAsync), input, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IAnnouncementRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeAnnouncementRepository: AnnouncementRepositoryFake, IAnnouncementRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<AnnouncementListResult> Page { get; set; } = new() { Items = [new AnnouncementListResult { Id = 3, Title = "Parish Feast", DateFrom = new DateTime(2026, 11, 15), CanEdit = true, PostTo = "All" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the announcement answered by GetByIdAsync.</summary>
        public AnnouncementResult? Announcement { get; set; } = new() { Id = 3, Title = "Parish Feast", Content = "Join us.", DateFrom = new DateTime(2026, 11, 15), Audiences = [new LookupResult { Id = -1, Name = "All" }] };

        /// <summary>Gets or sets the audiences answered by GetAudiencesAsync.</summary>
        public List<LookupResult> Audiences { get; set; } = [new LookupResult { Id = -1, Name = "All" }, new LookupResult { Id = 4, Name = "Catechist" }];

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public AnnouncementSaveResult Outcome { get; set; } = new() { Result = (int)AnnouncementSaveStatus.Done };

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AnnouncementListResult>> GetListAsync(AnnouncementQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the identifier and returns the configured announcement.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured announcement.</returns>
        public Task<AnnouncementResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Announcement);
        }

        /// <summary>Records the call and returns the configured audiences.</summary>
        /// <returns>The configured audiences.</returns>
        public Task<List<LookupResult>> GetAudiencesAsync()
        {
            return Answer(nameof(GetAudiencesAsync), null, Audiences);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AnnouncementSaveResult> AddAsync(AnnouncementDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AnnouncementSaveResult> UpdateAsync(AnnouncementUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AnnouncementSaveResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written IDapperHandler that runs nothing: it records the procedure, the parameters and the command type of every call and answers the default
    /// value, so a test can read the values a repository sends (the parish, the user and the role of the context).
    /// </summary>
    public sealed class RecordingDapperHandler: IDapperHandler
    {
        /// <summary>Gets the calls made, in order: the method, the SQL text or procedure name, the parameters and the command type.</summary>
        public List<(string Method, string Sql, DynamicParameters Parameters, CommandType CommandType)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method name.</param>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters (a DynamicParameters for the Parish repositories).</param>
        /// <param name="commandType">The command type.</param>
        public void Record(string method, string sql, object? parameters, CommandType commandType)
        {
            Calls.Add((method, sql, Assert.IsType<DynamicParameters>(parameters), commandType));
        }

        /// <summary>Records QueryAsync and answers no row.</summary>
        /// <typeparam name="T">The row type.</typeparam>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="commandType">The command type.</param>
        /// <returns>No row.</returns>
        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            Record(nameof(QueryAsync), sql, parameters, commandType);
            return Task.FromResult(Enumerable.Empty<T>());
        }

        /// <summary>Records QueryFirstOrDefaultAsync and answers the default.</summary>
        /// <typeparam name="T">The row type.</typeparam>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="commandType">The command type.</param>
        /// <returns>The default.</returns>
        public Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            Record(nameof(QueryFirstOrDefaultAsync), sql, parameters, commandType);
            return Task.FromResult(default(T));
        }

        /// <summary>Records QuerySingleAsync and answers the default.</summary>
        /// <typeparam name="T">The row type.</typeparam>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="commandType">The command type.</param>
        /// <returns>The default.</returns>
        public Task<T> QuerySingleAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            Record(nameof(QuerySingleAsync), sql, parameters, commandType);
            return Task.FromResult(default(T)!);
        }

        /// <summary>Records ExecuteScalarAsync and answers the default.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="commandType">The command type.</param>
        /// <returns>The default.</returns>
        public Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            Record(nameof(ExecuteScalarAsync), sql, parameters, commandType);
            return Task.FromResult(default(T));
        }

        /// <summary>Records ExecuteAsync and answers no row affected.</summary>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="commandType">The command type.</param>
        /// <returns>0.</returns>
        public Task<int> ExecuteAsync(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            Record(nameof(ExecuteAsync), sql, parameters, commandType);
            return Task.FromResult(0);
        }

        /// <summary>Records QueryMultipleAsync and answers the default without running the reader.</summary>
        /// <typeparam name="TResult">The result type.</typeparam>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters.</param>
        /// <param name="read">The reader callback (not run).</param>
        /// <param name="commandType">The command type.</param>
        /// <returns>The default.</returns>
        public Task<TResult> QueryMultipleAsync<TResult>(string sql, object? parameters, Func<SqlMapper.GridReader, Task<TResult>> read, CommandType commandType = CommandType.Text)
        {
            Record(nameof(QueryMultipleAsync), sql, parameters, commandType);
            return Task.FromResult(default(TResult)!);
        }
    }
}
