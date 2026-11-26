namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IReligiousPersonRepository: answers with the values a test sets and records the type and the argument it was asked for.
    /// </summary>
    public sealed class FakeReligiousPersonRepository: IReligiousPersonRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<ReligiousPersonBaseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the person answered by GetByIdAsync.</summary>
        public ReligiousPersonDetailResult? Person { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public ReligiousPersonOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, delete and photo methods.</summary>
        public ReligiousPersonSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the type received by the last call.</summary>
        public int ReceivedType { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the stored photo name received by the last SetPhotoAsync call.</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Records the call and returns the configured page.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ReligiousPersonBaseResult>> GetListAsync(int personType, ReligiousPersonQueryDTO query)
        {
            Record(personType, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured person.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured person.</returns>
        public Task<ReligiousPersonDetailResult?> GetByIdAsync(int personType, int id)
        {
            Record(personType, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Person);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <param name="personType">The type.</param>
        /// <returns>The configured lists.</returns>
        public Task<ReligiousPersonOptionsResult> GetOptionsAsync(int personType)
        {
            Record(personType, null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the call and returns the configured file name.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync(int personType, int id)
        {
            Record(personType, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFileName);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ReligiousPersonSaveResult> AddAsync(int personType, ReligiousPersonDTO input)
        {
            Record(personType, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ReligiousPersonSaveResult> UpdateAsync(int personType, ReligiousPersonUpdateDTO input)
        {
            Record(personType, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ReligiousPersonSaveResult> DeleteAsync(int personType, int id)
        {
            Record(personType, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and the stored name and returns the configured outcome.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <param name="photoFileName">The stored photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ReligiousPersonSaveResult> SetPhotoAsync(int personType, int id, string photoFileName)
        {
            Record(personType, id);
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ReligiousPersonSaveResult> RemovePhotoAsync(int personType, int id)
        {
            Record(personType, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its type and argument.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="argument">The argument.</param>
        public void Record(int personType, object? argument)
        {
            Calls++;
            ReceivedType = personType;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// In-memory fake of IFileHandlerService: keeps the saved files by relative path and records the deleted ones.
    /// </summary>
    public sealed class FakeFileHandlerService: IFileHandlerService
    {
        /// <summary>Gets the saved files by relative path.</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the relative paths passed to DeleteFile, in order.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Gets or sets a value indicating whether DeleteFile throws.</summary>
        public bool DeleteThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether the save throws.</summary>
        public bool SaveThrows { get; set; }

        /// <summary>Not used by the DPCommon services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Gets or sets the number of stream saves that succeed before every further stream save throws (null: none throws).</summary>
        public int? StreamSavesBeforeThrow { get; set; }

        /// <summary>Stores the content of the stream under the folder and a unique name made like the real handler's ("{GUID}_{UTC timestamp}{extension}").</summary>
        /// <param name="stream">The stream.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name prefix, or null for a GUID.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The path of the saved file (folder and name), as the real handler returns a full path.</returns>
        public async Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentNullException.ThrowIfNull(fileExtension);
            if (StreamSavesBeforeThrow is int left)
            {
                if (left <= 0)
                {
                    throw new IOException("test");
                }

                StreamSavesBeforeThrow = left - 1;
            }

            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy, cancellationToken);
            string name = $"{(string.IsNullOrWhiteSpace(fileName) ? Guid.NewGuid().ToString("N") : fileName)}_20261126000000000{(fileExtension.StartsWith('.') ? fileExtension : "." + fileExtension)}";
            Files[$"{directoryPath}/{name}"] = copy.ToArray();
            return $"{directoryPath}/{name}";
        }

        /// <summary>Not used by the DPCommon services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Stores the content of the file under the folder and name.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The name.</returns>
        public async Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            if (SaveThrows)
            {
                throw new IOException("test");
            }

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);
            Files[$"{directoryPath}/{fileName}"] = stream.ToArray();
            return fileName;
        }

        /// <summary>Not used by the DPCommon services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Reads a stored file.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The content, or null when it was not stored.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue($"{directoryPath}/{fileName}", out byte[]? content) ? content : null);
        }

        /// <summary>Records the deletion and removes the file.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>True when a file was removed.</returns>
        public bool DeleteFile(string filePath)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            if (DeleteThrows)
            {
                throw new IOException("test");
            }

            string normalized = filePath.Replace('\\', '/');
            Deleted.Add(normalized);
            return Files.Remove(normalized);
        }

        /// <summary>Not used by the DPCommon services.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The target folder.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// The user contexts the DPCommon tests use.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in Parish portal user of parish 12 in diocese 1.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }

    /// <summary>
    /// Hand-written IDapperHandler that runs nothing: it records the procedure, the parameters and the command type of every call and answers the default
    /// value, so a test can read the values a repository sends (the diocese and the user of the context, the type of the menu and the form).
    /// </summary>
    public sealed class RecordingDapperHandler: IDapperHandler
    {
        /// <summary>Gets the calls made, in order: the method, the SQL text or procedure name, the parameters and the command type.</summary>
        public List<(string Method, string Sql, DynamicParameters Parameters, CommandType CommandType)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method name.</param>
        /// <param name="sql">The SQL text or procedure name.</param>
        /// <param name="parameters">The parameters (a DynamicParameters for the DPCommon repositories).</param>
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
