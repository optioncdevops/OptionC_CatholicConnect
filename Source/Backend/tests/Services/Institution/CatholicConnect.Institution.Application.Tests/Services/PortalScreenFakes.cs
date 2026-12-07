namespace CatholicConnect.Institution.Application.Tests.Services
{
    /// <summary>
    /// A hand-written fake of IInstitutionRepository (Institution Profile, IN3).
    /// </summary>
    public sealed class FakeInstitutionRepository: IInstitutionRepository
    {
        /// <summary>Gets or sets the profile GetProfileAsync answers.</summary>
        public InstitutionDetailResult? Profile { get; set; } = new() { Institution = new InstitutionResult { Id = 14, Name = "St Mary School" } };

        /// <summary>Gets or sets the stored logo name.</summary>
        public string? LogoFileName { get; set; } = "logo.png";

        /// <summary>Gets or sets the answer of UpdateProfileAsync.</summary>
        public InstitutionSaveResult Saved { get; set; } = new() { Result = 1 };

        /// <summary>Gets the logo names UpdateProfileAsync received.</summary>
        public List<string?> SavedLogos { get; } = [];

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts a call and throws when asked.</summary>
        public void Touch()
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Answers Profile.</summary>
        /// <returns>The profile.</returns>
        public Task<InstitutionDetailResult?> GetProfileAsync()
        {
            Touch();
            return Task.FromResult(Profile);
        }

        /// <summary>Answers two short lists.</summary>
        /// <returns>The lists.</returns>
        public Task<InstitutionOptionsResult> GetOptionsAsync()
        {
            Touch();
            return Task.FromResult(new InstitutionOptionsResult { Countries = [new CountryOptionResult { CountryId = 1, CountryName = "United States", HasStates = true }] });
        }

        /// <summary>Answers LogoFileName.</summary>
        /// <returns>The stored name.</returns>
        public Task<string?> GetLogoFileNameAsync()
        {
            Touch();
            return Task.FromResult(LogoFileName);
        }

        /// <summary>Records the logo name and answers Saved.</summary>
        /// <param name="input">The form.</param>
        /// <param name="logoFileName">The stored logo name.</param>
        /// <returns>The outcome.</returns>
        public Task<InstitutionSaveResult> UpdateProfileAsync(InstitutionDTO input, string? logoFileName)
        {
            Touch();
            SavedLogos.Add(logoFileName);
            return Task.FromResult(Saved);
        }
    }

    /// <summary>
    /// A hand-written fake of IJobRoleRepository (Job Roles, IN3).
    /// </summary>
    public sealed class FakeJobRoleRepository: IJobRoleRepository
    {
        /// <summary>Gets or sets the role GetByIdAsync answers.</summary>
        public JobRoleResult? Role { get; set; } = new() { Id = 3, Name = "Teacher", RoleCategoryId = 3, CategoryName = "Faculty / Professional", SystemCode = "TEACHER", IsActive = true };

        /// <summary>Gets or sets the answer of the writes.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts a call and throws when asked.</summary>
        public void Touch()
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Answers a page with Role.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<JobRoleResult>> GetListAsync(JobRoleQueryDTO query)
        {
            Touch();
            return Task.FromResult(new PagedResult<JobRoleResult> { Items = Role is null ? [] : [Role], TotalCount = Role is null ? 0 : 1 });
        }

        /// <summary>Answers Role.</summary>
        /// <param name="id">The role.</param>
        /// <returns>The role.</returns>
        public Task<JobRoleResult?> GetByIdAsync(int id)
        {
            Touch();
            return Task.FromResult(Role);
        }

        /// <summary>Answers one active role.</summary>
        /// <returns>The roles.</returns>
        public Task<List<JobRoleOptionResult>> GetOptionsAsync()
        {
            Touch();
            return Task.FromResult(new List<JobRoleOptionResult> { new() { Id = 3, Name = "Teacher", RoleCategoryId = 3, CategoryName = "Faculty / Professional" } });
        }

        /// <summary>Answers one category.</summary>
        /// <returns>The categories.</returns>
        public Task<List<JobRoleCategoryResult>> GetCategoriesAsync()
        {
            Touch();
            return Task.FromResult(new List<JobRoleCategoryResult> { new() { Id = 1, Name = "Head" } });
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddAsync(JobRoleBaseDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateAsync(JobRoleDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The role.</param>
        /// <returns>The outcome.</returns>
        public Task<int> DeleteAsync(int id)
        {
            Touch();
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A hand-written fake of IInstitutionDocumentRepository (Documents, IN3).
    /// </summary>
    public sealed class FakeInstitutionDocumentRepository: IInstitutionDocumentRepository
    {
        /// <summary>Gets or sets the document GetByIdAsync answers.</summary>
        public InstitutionDocumentDetailResult? Document { get; set; } = new() { Id = 7, DocumentTypeId = 1, DocumentTypeName = "Charter / Articles", Title = "Charter" };

        /// <summary>Gets or sets the stored file GetFileAsync answers.</summary>
        public InstitutionDocumentFileResult? File { get; set; } = new() { FileName = "stored.pdf", OriginalFileName = "charter.pdf", ContentType = "application/pdf" };

        /// <summary>Gets or sets the answer of AddAsync and UpdateAsync.</summary>
        public int Outcome { get; set; } = 9;

        /// <summary>Gets or sets the answer of DeleteAsync.</summary>
        public InstitutionDocumentDeleteResult Deleted { get; set; } = new() { Result = 1, FileName = "stored.pdf" };

        /// <summary>Gets the records AddAsync received.</summary>
        public List<InstitutionDocumentRecordDTO> Records { get; } = [];

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts a call and throws when asked.</summary>
        public void Touch()
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<InstitutionDocumentResult>> GetListAsync(InstitutionDocumentQueryDTO query)
        {
            Touch();
            return Task.FromResult(new PagedResult<InstitutionDocumentResult>());
        }

        /// <summary>Answers Document.</summary>
        /// <param name="id">The document.</param>
        /// <returns>The document.</returns>
        public Task<InstitutionDocumentDetailResult?> GetByIdAsync(int id)
        {
            Touch();
            return Task.FromResult(Document);
        }

        /// <summary>Answers File.</summary>
        /// <param name="id">The document.</param>
        /// <returns>The stored file.</returns>
        public Task<InstitutionDocumentFileResult?> GetFileAsync(int id)
        {
            Touch();
            return Task.FromResult(File);
        }

        /// <summary>Answers one type.</summary>
        /// <returns>The types.</returns>
        public Task<List<InstitutionDocumentTypeResult>> GetTypesAsync()
        {
            Touch();
            return Task.FromResult(new List<InstitutionDocumentTypeResult> { new() { Id = 1, Name = "Charter / Articles" } });
        }

        /// <summary>Records the row and answers Outcome.</summary>
        /// <param name="record">The row.</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddAsync(InstitutionDocumentRecordDTO record)
        {
            Touch();
            Records.Add(record);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateAsync(InstitutionDocumentUpdateDTO input)
        {
            Touch();
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Deleted.</summary>
        /// <param name="id">The document.</param>
        /// <returns>The outcome and the stored name.</returns>
        public Task<InstitutionDocumentDeleteResult> DeleteAsync(int id)
        {
            Touch();
            return Task.FromResult(Deleted);
        }
    }

    /// <summary>
    /// An in-memory fake of IFileHandlerService: saved names, files present, deleted paths.
    /// </summary>
    public sealed class FakeFileHandlerService: IFileHandlerService
    {
        /// <summary>Gets the files present, by "folder/name".</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the names saved by SaveFileAsAsync, with their folder.</summary>
        public List<string> Saved { get; } = [];

        /// <summary>Gets the paths deleted.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Not used by the IN3 services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name prefix.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the IN3 services.</summary>
        /// <param name="stream">The content.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name prefix.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the IN3 services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Records the save and answers the wanted name.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The wanted name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The wanted name.</returns>
        public Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            Saved.Add(Path.Combine(directoryPath, fileName));
            return Task.FromResult(fileName);
        }

        /// <summary>Not used by the IN3 services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Answers a present file, or null.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The content, or null.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue(Path.Combine(directoryPath, fileName), out byte[]? content) ? content : null);
        }

        /// <summary>Records the delete.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>True.</returns>
        public bool DeleteFile(string filePath)
        {
            Deleted.Add(filePath);
            return true;
        }

        /// <summary>Not used by the IN3 services.</summary>
        /// <param name="sourcePath">The path.</param>
        /// <param name="destinationDirectory">The folder.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// In-memory uploaded files for the service tests.
    /// </summary>
    public static class UploadFiles
    {
        /// <summary>An uploaded file with the given name and content.</summary>
        /// <param name="name">The client file name.</param>
        /// <param name="content">The content.</param>
        /// <returns>The file.</returns>
        public static IFormFile File(string name, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(content);
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>Gets the first bytes of a PNG file.</summary>
        public static byte[] Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        /// <summary>Gets the first bytes of a PDF file.</summary>
        public static byte[] Pdf => "%PDF-1.7"u8.ToArray();
    }
}
