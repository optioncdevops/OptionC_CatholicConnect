namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICertificateTemplateService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCertificateTemplateService: ICertificateTemplateService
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

        /// <summary>Records GetTemplatesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplatesAsync()
        {
            return Record(nameof(GetTemplatesAsync));
        }

        /// <summary>Records GetTemplateOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplateOptionsAsync()
        {
            return Record(nameof(GetTemplateOptionsAsync));
        }

        /// <summary>Records CreateTemplateAsync and its input.</summary>
        /// <param name="input">The new template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            return Record(nameof(CreateTemplateAsync), input);
        }

        /// <summary>Records SaveTemplateAsync and its input.</summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveTemplateAsync(CertificateTemplateDTO input)
        {
            return Record(nameof(SaveTemplateAsync), input);
        }

        /// <summary>Records UpdateTemplateAsync and its input.</summary>
        /// <param name="input">The template, its name and description.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            return Record(nameof(UpdateTemplateAsync), input);
        }

        /// <summary>Records DeleteTemplateAsync and its identifier.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteTemplateAsync(int id)
        {
            return Record(nameof(DeleteTemplateAsync), id);
        }

        /// <summary>Records GetBannerAsync and its identifier.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBannerAsync(int id)
        {
            return Record(nameof(GetBannerAsync), id);
        }

        /// <summary>Records UploadBannerAsync and its input.</summary>
        /// <param name="input">The template and the image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadBannerAsync(CertificateTemplateBannerDTO input)
        {
            return Record(nameof(UploadBannerAsync), input);
        }

        /// <summary>Records RemoveBannerAsync and its identifier.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveBannerAsync(int id)
        {
            return Record(nameof(RemoveBannerAsync), id);
        }
    }
}
