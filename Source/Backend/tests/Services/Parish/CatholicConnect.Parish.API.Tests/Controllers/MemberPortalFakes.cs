namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IFamilyProfileService: answers with the configured ResultArgs and records the calls.
    /// </summary>
    public sealed class FakeFamilyProfileService: IFamilyProfileService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetOwnFamilyAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOwnFamilyAsync()
        {
            Calls.Add(nameof(GetOwnFamilyAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateOwnFamilyAsync.</summary>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateOwnFamilyAsync(FamilyProfileUpdateDTO input)
        {
            Calls.Add(nameof(UpdateOwnFamilyAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentalRecordService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSacramentalRecordService: ISacramentalRecordService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetViewableMembersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetViewableMembersAsync()
        {
            Calls.Add(nameof(GetViewableMembersAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetRecordsAsync.</summary>
        /// <param name="query">The member filter.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRecordsAsync(SacramentalRecordQueryDTO query)
        {
            Calls.Add(nameof(GetRecordsAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSacramentStatusAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSacramentStatusAsync()
        {
            Calls.Add(nameof(GetSacramentStatusAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberProfileService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMemberProfileService: IMemberProfileService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetOwnProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOwnProfileAsync()
        {
            Calls.Add(nameof(GetOwnProfileAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="memberId">The member of the family, or null for the own photo.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int? memberId)
        {
            Calls.Add(nameof(GetPhotoAsync));
            LastArgument = memberId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UploadPhotoAsync.</summary>
        /// <param name="input">The photo.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input)
        {
            Calls.Add(nameof(UploadPhotoAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateOwnContactAsync.</summary>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateOwnContactAsync(MemberProfileContactDTO input)
        {
            Calls.Add(nameof(UpdateOwnContactAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records RemovePhotoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemovePhotoAsync()
        {
            Calls.Add(nameof(RemovePhotoAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberProfileRepository for the tests that run the real MemberProfileService behind the controller: answers with the values a
    /// test sets and counts the calls.
    /// </summary>
    public sealed class FakeMemberProfileRepository: IMemberProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetOwnProfileAsync.</summary>
        public MemberProfileResult? Profile { get; set; } = new() { Member = new MemberProfileMemberResult { Id = 4, FirstName = "Ann", LastName = "Smith" } };

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by UpdateOwnContactAsync and SetOwnPhotoAsync.</summary>
        public MemberProfileSaveResult Outcome { get; set; } = new() { Result = (int)MemberProfileSaveStatus.Done };

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<MemberProfileResult?> GetOwnProfileAsync()
        {
            Calls++;
            return Task.FromResult(Profile);
        }

        /// <summary>Counts the call and returns the configured file name.</summary>
        /// <param name="memberId">The member of the family, or null for the own photo.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync(int? memberId)
        {
            Calls++;
            return Task.FromResult(PhotoFileName);
        }

        /// <summary>Counts the call and returns the configured outcome.</summary>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberProfileSaveResult> UpdateOwnContactAsync(MemberProfileContactDTO input)
        {
            Calls++;
            return Task.FromResult(Outcome);
        }

        /// <summary>Counts the call and returns the configured outcome.</summary>
        /// <param name="photoFileName">The stored name, or null to remove the photo.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberProfileSaveResult> SetOwnPhotoAsync(string? photoFileName)
        {
            Calls++;
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Read-only in-memory fake of IFileHandlerService for the photo read through the real MemberProfileService: answers the files a test stores by relative
    /// path; every write throws, as no test of the controller writes a file.
    /// </summary>
    public sealed class FakeReadOnlyFileHandlerService: IFileHandlerService
    {
        /// <summary>Gets the stored files by relative path ("{folder}/{name}").</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Not used by the controller tests.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the controller tests.</summary>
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

        /// <summary>Not used by the controller tests.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the controller tests.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the controller tests.</summary>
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

        /// <summary>Not used by the controller tests.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public bool DeleteFile(string filePath)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the controller tests.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The target folder.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }
}
