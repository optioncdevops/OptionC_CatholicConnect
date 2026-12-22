namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDioceseSettingService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeDioceseSettingService: IDioceseSettingService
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

        /// <summary>Records GetSettingAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSettingAsync()
        {
            return Record(nameof(GetSettingAsync));
        }

        /// <summary>Records GetBrandingAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBrandingAsync()
        {
            return Record(nameof(GetBrandingAsync));
        }

        /// <summary>Records GetBannerAsync.</summary>
        /// <param name="bannerId">The banner.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBannerAsync(int bannerId)
        {
            return Record(nameof(GetBannerAsync), bannerId);
        }

        /// <summary>Records AddBannerAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddBannerAsync(DioceseBannerDTO input)
        {
            return Record(nameof(AddBannerAsync), input);
        }

        /// <summary>Records GetTimeZoneAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTimeZoneAsync()
        {
            return Record(nameof(GetTimeZoneAsync));
        }

        /// <summary>Records SaveTimeZoneAsync.</summary>
        /// <param name="input">The zone.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveTimeZoneAsync(DioceseTimeZoneDTO input)
        {
            return Record(nameof(SaveTimeZoneAsync), input);
        }

        /// <summary>Records SaveSettingAsync.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSettingAsync(DioceseSettingDTO input)
        {
            return Record(nameof(SaveSettingAsync), input);
        }

        /// <summary>Records DeleteBannerAsync.</summary>
        /// <param name="bannerId">The banner.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteBannerAsync(int bannerId)
        {
            return Record(nameof(DeleteBannerAsync), bannerId);
        }

        /// <summary>Records DeleteLogoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteLogoAsync()
        {
            return Record(nameof(DeleteLogoAsync));
        }

        /// <summary>Records DeleteSignatureAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSignatureAsync()
        {
            return Record(nameof(DeleteSignatureAsync));
        }

        /// <summary>Records GetLogoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLogoAsync()
        {
            return Record(nameof(GetLogoAsync));
        }

        /// <summary>Records GetSignatureAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSignatureAsync()
        {
            return Record(nameof(GetSignatureAsync));
        }

        /// <summary>Records SaveLogoAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveLogoAsync(DioceseLogoDTO input)
        {
            return Record(nameof(SaveLogoAsync), input);
        }

        /// <summary>Records SaveSignatureAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSignatureAsync(DioceseSignatureDTO input)
        {
            return Record(nameof(SaveSignatureAsync), input);
        }
    }
}
