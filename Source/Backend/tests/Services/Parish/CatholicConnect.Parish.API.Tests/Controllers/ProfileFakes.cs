namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IProfileService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeProfileService: IProfileService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileAsync()
        {
            return Record(nameof(GetProfileAsync));
        }

        /// <summary>Records ChangeEmailAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeEmailAsync(ChangeEmailDTO input)
        {
            return Record(nameof(ChangeEmailAsync), input);
        }

        /// <summary>Records SendEmailChangeCodeAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendEmailChangeCodeAsync(SendEmailChangeCodeDTO input)
        {
            return Record(nameof(SendEmailChangeCodeAsync), input);
        }

        /// <summary>Records UpdateMobileAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMobileAsync(MobileDTO input)
        {
            return Record(nameof(UpdateMobileAsync), input);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync()
        {
            return Record(nameof(GetPhotoAsync));
        }

        /// <summary>Records GetAccountPhotoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAccountPhotoAsync()
        {
            return Record(nameof(GetAccountPhotoAsync));
        }

        /// <summary>Records UploadPhotoAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input)
        {
            return Record(nameof(UploadPhotoAsync), input);
        }

        /// <summary>Records UpdateContactAsync.</summary>
        /// <param name="input">The contact details.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateContactAsync(ContactDTO input)
        {
            return Record(nameof(UpdateContactAsync), input);
        }

        /// <summary>Records RemovePhotoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemovePhotoAsync()
        {
            return Record(nameof(RemovePhotoAsync));
        }
    }
}
