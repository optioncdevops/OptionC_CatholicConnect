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

        /// <summary>Records GetSelectedTemplatesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSelectedTemplatesAsync()
        {
            return Record(nameof(GetSelectedTemplatesAsync));
        }

        /// <summary>Records SaveTemplateAsync and its input.</summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveTemplateAsync(CertificateTemplateDTO input)
        {
            return Record(nameof(SaveTemplateAsync), input);
        }

        /// <summary>Records GetTemplateImageAsync and its id.</summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplateImageAsync(int templateId)
        {
            return Record(nameof(GetTemplateImageAsync), templateId);
        }

        /// <summary>Records AddCustomTemplateAsync and its input.</summary>
        /// <param name="input">The custom template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCustomTemplateAsync(CustomCertificateTemplateDTO input)
        {
            return Record(nameof(AddCustomTemplateAsync), input);
        }

        /// <summary>Records DeleteCustomTemplateAsync and its id.</summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCustomTemplateAsync(int templateId)
        {
            return Record(nameof(DeleteCustomTemplateAsync), templateId);
        }
    }
}
