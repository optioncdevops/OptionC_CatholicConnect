namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IUserRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeUserRepository: IUserRepository
    {
        /// <summary>Gets or sets the page answered by GetUserListAsync.</summary>
        public PagedResult<UserBaseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the user answered by GetUserByIdAsync.</summary>
        public UserResult? User { get; set; }

        /// <summary>Gets or sets the roles answered by GetRoleListAsync.</summary>
        public List<RoleResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public UserSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the password received by the last AddUserAsync call.</summary>
        public string? ReceivedPassword { get; private set; }

        /// <summary>Gets the photo file name received by the last AddUserAsync or UpdateUserAsync call.</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Gets the state received by the last UpdateUserStatusAsync call.</summary>
        public bool? ReceivedIsActive { get; private set; }

        /// <summary>Gets the identifier received by the last GetUserByIdAsync, GetPhotoFileNameAsync or DeleteUserAsync call.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<UserBaseResult>> GetUserListAsync(UserQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured user.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured user.</returns>
        public Task<UserResult?> GetUserByIdAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(User);
        }

        /// <summary>Counts the call and returns the configured roles.</summary>
        /// <returns>The configured roles.</returns>
        public Task<List<RoleResult>> GetRoleListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Roles);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFileName);
        }

        /// <summary>Records the password and photo name and returns the configured outcome.</summary>
        /// <param name="input">The new user.</param>
        /// <param name="password">The password.</param>
        /// <param name="photoFileName">The photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<UserSaveResult> AddUserAsync(UserDTO input, string password, string? photoFileName)
        {
            Calls++;
            ReceivedPassword = password;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the photo name and returns the configured outcome.</summary>
        /// <param name="input">The changes.</param>
        /// <param name="photoFileName">The photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<UserSaveResult> UpdateUserAsync(UserUpdateDTO input, string? photoFileName)
        {
            Calls++;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and the new state and returns the configured outcome.</summary>
        /// <param name="input">The status change.</param>
        /// <returns>The configured outcome.</returns>
        public Task<UserSaveResult> UpdateUserStatusAsync(UserStatusDTO input)
        {
            Calls++;
            ArgumentNullException.ThrowIfNull(input);
            ReceivedId = input.Id;
            ReceivedIsActive = input.IsActive;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and the password and returns the configured outcome.</summary>
        /// <param name="input">The new password.</param>
        /// <returns>The configured outcome.</returns>
        public Task<UserSaveResult> ResetUserPasswordAsync(UserPasswordDTO input)
        {
            Calls++;
            ArgumentNullException.ThrowIfNull(input);
            ReceivedId = input.Id;
            ReceivedPassword = input.NewPassword;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<UserSaveResult> DeleteUserAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ILookupRepository.
    /// </summary>
    public sealed class FakeLookupRepository: ILookupRepository
    {
        /// <summary>Gets or sets the countries answered.</summary>
        public List<CountryResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the states answered.</summary>
        public List<StateResult> States { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the country asked for by the last GetStateListAsync call.</summary>
        public int RequestedCountryId { get; private set; }

        /// <summary>Returns the configured countries.</summary>
        /// <returns>The countries.</returns>
        public Task<List<CountryResult>> GetCountryListAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Countries);
        }

        /// <summary>Records the country and returns the configured states.</summary>
        /// <param name="countryId">The country.</param>
        /// <returns>The states.</returns>
        public Task<List<StateResult>> GetStateListAsync(int countryId)
        {
            RequestedCountryId = countryId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(States);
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

        /// <summary>Not used by the user service.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the user service.</summary>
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

        /// <summary>Not used by the user service.</summary>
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

        /// <summary>Not used by the user service.</summary>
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

        /// <summary>Not used by the user service.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The target folder.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }
}
