namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILookupRepository: answers the configured lists or throws.
    /// </summary>
    public sealed class FakeLookupRepository: ILookupRepository
    {
        /// <summary>Gets or sets the list every method answers.</summary>
        public List<LookupResult> Rows { get; set; } = [new LookupResult { Id = 1, Name = "One", Code = "ON" }];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Returns the configured list.</summary>
        /// <returns>The list.</returns>
        public Task<List<LookupResult>> GetStatesAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Rows);
        }

        /// <summary>Returns the configured list.</summary>
        /// <returns>The list.</returns>
        public Task<List<LookupResult>> GetCountriesAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Rows);
        }

        /// <summary>Returns the configured list.</summary>
        /// <returns>The list.</returns>
        public Task<List<LookupResult>> GetRelationTypesAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Rows);
        }
    }

    /// <summary>
    /// Hand-written fake of IOrganizationRepository: answers the configured rows and outcome, records the inputs, or throws.
    /// </summary>
    public sealed class FakeOrganizationRepository: IOrganizationRepository
    {
        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public OrganizationDetailResult? Organization { get; set; }

        /// <summary>Gets or sets the answer of GetLogoFileNameAsync.</summary>
        public StoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the outcome code of every write.</summary>
        public int Outcome { get; set; } = (int)DirectoryOutcome.Done;

        /// <summary>Gets or sets the file name the logo write replaced.</summary>
        public string? PreviousFileName { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input or argument received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Gets the file name passed to SetLogoAsync.</summary>
        public string? SavedFileName { get; private set; }

        /// <summary>Returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<OrganizationListResult>> GetListAsync(OrganizationQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<OrganizationListResult> { Items = [new OrganizationListResult { OrganizationId = 7 }], TotalCount = 1 });
        }

        /// <summary>Returns the configured organisation.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The organisation.</returns>
        public Task<OrganizationDetailResult?> GetByIdAsync(int organizationId)
        {
            LastInput = organizationId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Organization);
        }

        /// <summary>Returns the configured file name row.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The row.</returns>
        public Task<StoredFileResult?> GetLogoFileNameAsync(int organizationId)
        {
            LastInput = organizationId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<OrganizationBaseResult>> GetAccessRightsAsync(OrganizationQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<OrganizationBaseResult>());
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<OrganizationSaveResult> CreateAsync(OrganizationCreateDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new OrganizationSaveResult { Outcome = Outcome, OrganizationId = 1200 });
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <param name="fileName">The file name.</param>
        /// <returns>The outcome.</returns>
        public Task<OrganizationLogoResult> SetLogoAsync(int organizationId, string fileName)
        {
            LastInput = organizationId;
            SavedFileName = fileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new OrganizationLogoResult { Outcome = Outcome, OrganizationId = organizationId, PreviousFileName = PreviousFileName });
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<OrganizationSaveResult> UpdateAsync(OrganizationUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new OrganizationSaveResult { Outcome = Outcome, OrganizationId = input.OrganizationId });
        }

        /// <summary>Returns a done outcome.</summary>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        public Task<AccessSaveResult> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new AccessSaveResult { Outcome = 1, RowsAffected = input.Items.Count });
        }
    }

    /// <summary>
    /// Hand-written fake of IDonorRepository: answers the configured rows and outcome, records the inputs, or throws.
    /// </summary>
    public sealed class FakeDonorRepository: IDonorRepository
    {
        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public DonorProfileResult? Profile { get; set; }

        /// <summary>Gets or sets the answer of GetPhotoFileNameAsync.</summary>
        public StoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the answer of GetGroupMembersAsync.</summary>
        public List<GroupMemberResult>? Members { get; set; }

        /// <summary>Gets or sets the answer of GetDateRangeAsync (both dates null = no listed member).</summary>
        public ListDateRangeResult DateRange { get; set; } = new();

        /// <summary>Gets or sets the outcome code of every write.</summary>
        public int Outcome { get; set; } = (int)DirectoryOutcome.Done;

        /// <summary>Gets or sets the file name the photo write replaced.</summary>
        public string? PreviousFileName { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input or argument received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Gets the file name passed to SetPhotoAsync.</summary>
        public string? SavedFileName { get; private set; }

        /// <summary>Returns a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DonorListResult>> GetListAsync(DonorListQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<DonorListResult> { Items = [new DonorListResult { UserId = 5 }], TotalCount = 1 });
        }

        /// <summary>Returns the configured profile.</summary>
        /// <param name="donorId">The member.</param>
        /// <returns>The profile.</returns>
        public Task<DonorProfileResult?> GetByIdAsync(int donorId)
        {
            LastInput = donorId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Returns the configured file name row.</summary>
        /// <param name="donorId">The member.</param>
        /// <returns>The row.</returns>
        public Task<StoredFileResult?> GetPhotoFileNameAsync(int donorId)
        {
            LastInput = donorId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<GroupListResult>> GetGroupsAsync(DonorQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<GroupListResult>());
        }

        /// <summary>Returns the configured members.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The members.</returns>
        public Task<List<GroupMemberResult>?> GetGroupMembersAsync(int groupId)
        {
            LastInput = groupId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DonorRightResult>> GetRightsAsync(DonorQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<DonorRightResult>());
        }

        /// <summary>Returns the configured date range.</summary>
        /// <returns>The range.</returns>
        public Task<ListDateRangeResult> GetDateRangeAsync()
        {
            LastInput = null;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(DateRange);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorSaveResult> CreateAsync(DonorCreateDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorSaveResult { Outcome = Outcome, UserId = 900 });
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="donorId">The member.</param>
        /// <param name="fileName">The file name.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorPhotoResult> SetPhotoAsync(int donorId, string fileName)
        {
            LastInput = donorId;
            SavedFileName = fileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorPhotoResult { Outcome = Outcome, UserId = donorId, PreviousFileName = PreviousFileName });
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorSaveResult> UpdateAsync(DonorUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorSaveResult { Outcome = Outcome, UserId = input.DonorId });
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The donor and the password.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorSaveResult> SetPasswordAsync(DonorPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorSaveResult { Outcome = Outcome, UserId = input.DonorId });
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The member and the role.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorSaveResult> ChangeRoleAsync(DonorRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorSaveResult { Outcome = Outcome, UserId = input.DonorId });
        }

        /// <summary>Returns a done outcome.</summary>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        public Task<AccessSaveResult> SaveRightsAsync(DonorAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new AccessSaveResult { Outcome = 1, RowsAffected = input.Items.Count });
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="donorId">The member.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorSaveResult> DeleteAsync(int donorId)
        {
            LastInput = donorId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorSaveResult { Outcome = Outcome, UserId = donorId });
        }
    }

    /// <summary>
    /// Hand-written fake of IProfileRepository: answers the configured profile and outcome, records the inputs, or throws.
    /// </summary>
    public sealed class FakeProfileRepository: IProfileRepository
    {
        /// <summary>Gets or sets the answer of GetAsync.</summary>
        public DonorProfileResult? Profile { get; set; }

        /// <summary>Gets or sets the answer of GetPhotoFileNameAsync.</summary>
        public StoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the outcome code of every write.</summary>
        public int Outcome { get; set; } = (int)DirectoryOutcome.Done;

        /// <summary>Gets or sets the file name the photo write replaced.</summary>
        public string? PreviousFileName { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last profile received.</summary>
        public ProfileDTO? LastInput { get; private set; }

        /// <summary>Gets the file name passed to SetPhotoAsync.</summary>
        public string? SavedFileName { get; private set; }

        /// <summary>Returns the configured profile.</summary>
        /// <returns>The profile.</returns>
        public Task<DonorProfileResult?> GetAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Returns the configured file name row.</summary>
        /// <returns>The row.</returns>
        public Task<StoredFileResult?> GetPhotoFileNameAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="fileName">The file name.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorPhotoResult> SetPhotoAsync(string fileName)
        {
            SavedFileName = fileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorPhotoResult { Outcome = Outcome, PreviousFileName = PreviousFileName });
        }

        /// <summary>Records the profile and returns the configured outcome.</summary>
        /// <param name="input">The profile.</param>
        /// <returns>The outcome.</returns>
        public Task<DonorSaveResult> UpdateAsync(ProfileDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorSaveResult { Outcome = Outcome });
        }
    }

    /// <summary>
    /// In-memory fake of IFileHandlerService: keeps the saved files by relative path ("{folder}/{name}") and records the deleted ones.
    /// </summary>
    public sealed class FakeFileHandler: IFileHandlerService
    {
        /// <summary>Gets the stored files by relative path.</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the relative paths passed to DeleteFile, in order.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Gets or sets a value indicating whether a save throws.</summary>
        public bool SaveThrows { get; set; }

        /// <summary>Not used by the Donor services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the Donor services.</summary>
        /// <param name="stream">The stream.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the Donor services.</summary>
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

        /// <summary>Not used by the Donor services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Returns a stored file, or null.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The content, or null.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue($"{directoryPath}/{fileName}", out byte[]? content) ? content : null);
        }

        /// <summary>Records and removes a stored file.</summary>
        /// <param name="filePath">The relative path (folder and name joined by the platform separator).</param>
        /// <returns>True when a file was removed.</returns>
        public bool DeleteFile(string filePath)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            string key = filePath.Replace('\\', '/');
            Deleted.Add(key);
            return Files.Remove(key);
        }

        /// <summary>Not used by the Donor services.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The destination.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Builds in-memory uploaded files for the tests.
    /// </summary>
    public static class TestFiles
    {
        /// <summary>A small PNG file.</summary>
        /// <param name="name">The client file name.</param>
        /// <returns>The file.</returns>
        public static IFormFile Png(string name = "photo.png")
        {
            byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }
    }
}
