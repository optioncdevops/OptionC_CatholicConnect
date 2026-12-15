namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IProfileRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeProfileRepository: IProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetProfileAsync.</summary>
        public ProfileResult? Profile { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public ProfileOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by UpdateContactAsync.</summary>
        public ProfileSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by SetPhotoAsync and RemovePhotoAsync.</summary>
        public ProfilePhotoSaveResult PhotoOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the contact details received by the last UpdateContactAsync call.</summary>
        public ContactDTO? ReceivedContact { get; private set; }

        /// <summary>Gets the stored file name received by the last SetPhotoAsync call.</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<ProfileResult?> GetProfileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<ProfileOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Counts the call and returns the configured file name.</summary>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFileName);
        }

        /// <summary>Records the contact details and returns the configured outcome.</summary>
        /// <param name="input">The contact details.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ProfileSaveResult> UpdateContactAsync(ContactDTO input)
        {
            Calls++;
            ReceivedContact = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Gets the mobile number received by the last UpdateMobileAsync call.</summary>
        public MobileDTO? ReceivedMobile { get; private set; }

        /// <summary>Gets the email change received by the last ChangeEmailAsync call.</summary>
        public ChangeEmailDTO? ReceivedEmail { get; private set; }

        /// <summary>Records the email change and returns the configured outcome (a ProfileEmailStatus value).</summary>
        /// <param name="input">The new email and the code.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ProfileSaveResult> ChangeEmailAsync(ChangeEmailDTO input)
        {
            Calls++;
            ReceivedEmail = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Gets the new email received by the last SaveEmailChangeCodeAsync call.</summary>
        public SendEmailChangeCodeDTO? ReceivedCodeEmail { get; private set; }

        /// <summary>Gets the code received by the last SaveEmailChangeCodeAsync call.</summary>
        public string? ReceivedCode { get; private set; }

        /// <summary>Records the new email and the code and returns the configured outcome (a ProfileEmailStatus value).</summary>
        /// <param name="input">The new email.</param>
        /// <param name="code">The code.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ProfileSaveResult> SaveEmailChangeCodeAsync(SendEmailChangeCodeDTO input, string code)
        {
            Calls++;
            ReceivedCodeEmail = input;
            ReceivedCode = code;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the mobile number and returns the configured outcome.</summary>
        /// <param name="input">The mobile number.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ProfileSaveResult> UpdateMobileAsync(MobileDTO input)
        {
            Calls++;
            ReceivedMobile = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the stored name and returns the configured photo outcome.</summary>
        /// <param name="photoFileName">The stored name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ProfilePhotoSaveResult> SetPhotoAsync(string photoFileName)
        {
            Calls++;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoOutcome);
        }

        /// <summary>Counts the call and returns the configured photo outcome.</summary>
        /// <returns>The configured outcome.</returns>
        public Task<ProfilePhotoSaveResult> RemovePhotoAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoOutcome);
        }
    }
}
