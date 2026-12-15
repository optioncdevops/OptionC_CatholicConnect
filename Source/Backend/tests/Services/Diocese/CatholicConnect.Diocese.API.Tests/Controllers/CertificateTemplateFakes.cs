namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICertificateTemplateService (Diocese Report Settings): every method answers with the same configured ResultArgs and records its name and argument.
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

        /// <summary>Records GetBannerAsync.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBannerAsync(int id)
        {
            return Record(nameof(GetBannerAsync), id);
        }

        /// <summary>Records CreateTemplateAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            return Record(nameof(CreateTemplateAsync), input);
        }

        /// <summary>Records UpdateTemplateAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            return Record(nameof(UpdateTemplateAsync), input);
        }

        /// <summary>Records SetForAllParishesAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetForAllParishesAsync(CertificateTemplateForAllParishesDTO input)
        {
            return Record(nameof(SetForAllParishesAsync), input);
        }

        /// <summary>Records DeleteTemplateAsync.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteTemplateAsync(int id)
        {
            return Record(nameof(DeleteTemplateAsync), id);
        }

        /// <summary>Records ClearForAllParishesAsync.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ClearForAllParishesAsync(int id)
        {
            return Record(nameof(ClearForAllParishesAsync), id);
        }
    }
}
