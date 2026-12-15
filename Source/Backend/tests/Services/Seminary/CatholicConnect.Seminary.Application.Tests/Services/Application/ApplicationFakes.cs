namespace CatholicConnect.Seminary.Application.Tests.Services.Application
{
    /// <summary>
    /// Hand-written fake of IApplicationRepository: answers the configured outcome, detail and document, or throws, and records the calls and the stored-file record.
    /// </summary>
    public sealed class FakeApplicationRepository: IApplicationRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the application GetByIdAsync answers.</summary>
        public ApplicationDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the document GetDocumentAsync answers.</summary>
        public DocumentFileResult Document { get; set; } = new() { Result = -6 };

        /// <summary>Gets or sets the counts GetCountsAsync answers.</summary>
        public ApplicationCountsResult Counts { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the record AttachDocumentAsync received, or null.</summary>
        public ApplicationDocumentRecordDTO? Record { get; private set; }

        /// <summary>Answers an empty page, or throws.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ApplicationListResult>> GetListAsync(ApplicationQueryDTO query)
        {
            Calls.Add(nameof(GetListAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new PagedResult<ApplicationListResult>());
        }

        /// <summary>Answers Counts, or throws.</summary>
        /// <returns>The configured counts.</returns>
        public Task<ApplicationCountsResult> GetCountsAsync()
        {
            Calls.Add(nameof(GetCountsAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Counts);
        }

        /// <summary>Answers Detail.</summary>
        /// <param name="id">The application (ignored).</param>
        /// <returns>The configured detail.</returns>
        public Task<ApplicationDetailResult?> GetByIdAsync(int id)
        {
            Calls.Add(nameof(GetByIdAsync));
            return Task.FromResult(Detail);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<ApplicationLookupsResult> GetLookupsAsync()
        {
            Calls.Add(nameof(GetLookupsAsync));
            return Task.FromResult(new ApplicationLookupsResult());
        }

        /// <summary>Answers no rows.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>No rows.</returns>
        public Task<List<DuplicateResult>> GetDuplicatesAsync(DuplicateQueryDTO query)
        {
            Calls.Add(nameof(GetDuplicatesAsync));
            return Task.FromResult(new List<DuplicateResult>());
        }

        /// <summary>Answers Document.</summary>
        /// <param name="documentId">The document (ignored).</param>
        /// <returns>The configured document.</returns>
        public Task<DocumentFileResult> GetDocumentAsync(int documentId)
        {
            Calls.Add(nameof(GetDocumentAsync));
            return Task.FromResult(Document);
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The application (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddAsync(ApplicationDTO input)
        {
            Calls.Add(nameof(AddAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Keeps the record and answers Outcome, or throws.</summary>
        /// <param name="record">The row and the stored file.</param>
        /// <returns>The outcome.</returns>
        public Task<int> AttachDocumentAsync(ApplicationDocumentRecordDTO record)
        {
            Calls.Add(nameof(AttachDocumentAsync));
            Record = record;
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The application (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateAsync(ApplicationUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The row (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateItemAsync(ChecklistItemDTO input)
        {
            Calls.Add(nameof(UpdateItemAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The application (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AcceptAsync(AcceptApplicationDTO input)
        {
            Calls.Add(nameof(AcceptAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The application (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ReturnAsync(ReturnApplicationDTO input)
        {
            Calls.Add(nameof(ReturnAsync));
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written in-memory fake of IFileHandlerService: holds files keyed by "folder/name" and records the removals.
    /// </summary>
    public sealed class FakeSeminaryFileHandler: IFileHandlerService
    {
        /// <summary>Gets the files held, keyed by "folder/name".</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the paths passed to DeleteFile.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Gives the key of a file.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The file name.</param>
        /// <returns>The key.</returns>
        public static string Key(string directoryPath, string fileName)
        {
            return Path.Combine(directoryPath, fileName);
        }

        /// <summary>Not used by the Seminary tests.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the Seminary tests.</summary>
        /// <param name="stream">The content.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the Seminary tests.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Holds the file under the name given.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>The name.</returns>
        public async Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, cancellationToken);
            Files[Key(directoryPath, fileName)] = buffer.ToArray();
            return fileName;
        }

        /// <summary>Not used by the Seminary tests.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>Never returns.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Answers the file held, or null.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>The content, or null.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue(Key(directoryPath, fileName), out byte[]? content) ? content : null);
        }

        /// <summary>Removes the file and records the path.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>True when a file was held.</returns>
        public bool DeleteFile(string filePath)
        {
            Deleted.Add(filePath);
            return Files.Remove(filePath);
        }

        /// <summary>Not used by the Seminary tests.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The destination.</param>
        /// <returns>Never returns.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }
}
