namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IProfileRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeProfileRepository: IProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetProfileAsync.</summary>
        public ProfileResult? Profile { get; set; }

        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public ProfileOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the photo file answered by GetPhotoFileAsync (null stands for an account that does not exist).</summary>
        public ProfilePhotoFileResult? PhotoFile { get; set; } = new() { RoleId = 1 };

        /// <summary>Gets or sets the outcome answered by UpdateContactAsync.</summary>
        public ProfileSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by SetPhotoAsync and RemovePhotoAsync.</summary>
        public ProfilePhotoSaveResult PhotoOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the contact received by UpdateContactAsync.</summary>
        public ContactDTO? ReceivedContact { get; private set; }

        /// <summary>Gets the file name received by SetPhotoAsync.</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<ProfileResult?> GetProfileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Returns the configured options.</summary>
        /// <returns>The configured options.</returns>
        public Task<ProfileOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Returns the configured photo file.</summary>
        /// <returns>The configured photo file.</returns>
        public Task<ProfilePhotoFileResult?> GetPhotoFileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFile);
        }

        /// <summary>Records the contact and returns the configured outcome.</summary>
        /// <param name="input">The contact details.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ProfileSaveResult> UpdateContactAsync(ContactDTO input)
        {
            Calls++;
            ReceivedContact = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the file name and returns the configured photo outcome.</summary>
        /// <param name="photoFileName">The server-chosen file name.</param>
        /// <returns>The configured photo outcome.</returns>
        public Task<ProfilePhotoSaveResult> SetPhotoAsync(string photoFileName)
        {
            Calls++;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoOutcome);
        }

        /// <summary>Returns the configured photo outcome.</summary>
        /// <returns>The configured photo outcome.</returns>
        public Task<ProfilePhotoSaveResult> RemovePhotoAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoOutcome);
        }
    }
}
