namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICertificateTemplateRepository: answers with the values a test sets and records what it was asked, in order.
    /// </summary>
    public sealed class FakeCertificateTemplateRepository: ICertificateTemplateRepository
    {
        /// <summary>Gets or sets the templates GetTemplatesAsync answers.</summary>
        public List<CertificateTemplateResult> Templates { get; set; } = [];

        /// <summary>Gets or sets the file name GetBannerFileNameAsync answers.</summary>
        public string? BannerFileName { get; set; }

        /// <summary>Gets or sets the outcome CreateTemplateAsync answers.</summary>
        public CertificateTemplateCreateResult CreateOutcome { get; set; } = new() { Result = 1, Id = 100005, Code = "Custom100005" };

        /// <summary>Gets or sets the outcome SetBannerAsync answers.</summary>
        public CertificateTemplateBannerResult SetBannerOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome UpdateTemplateAsync, SetForAllParishesAsync and ClearForAllParishesAsync answer.</summary>
        public CertificateTemplateSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome DeleteTemplateAsync answers.</summary>
        public CertificateTemplateBannerResult DeleteOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome RemoveBannerAsync answers.</summary>
        public CertificateTemplateBannerResult RemoveBannerOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether only SetBannerAsync throws.</summary>
        public bool SetBannerThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether only DeleteTemplateAsync throws.</summary>
        public bool DeleteThrows { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the template identifier received by the last call that takes one.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the stored banner file name received by the last SetBannerAsync call.</summary>
        public string? ReceivedBannerFileName { get; private set; }

        /// <summary>Records GetTemplatesAsync.</summary>
        /// <returns>The configured templates.</returns>
        public Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            Calls.Add(nameof(GetTemplatesAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Templates);
        }

        /// <summary>Records GetBannerFileNameAsync.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetBannerFileNameAsync(int id)
        {
            Calls.Add(nameof(GetBannerFileNameAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(BannerFileName);
        }

        /// <summary>Records CreateTemplateAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            Calls.Add(nameof(CreateTemplateAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(CreateOutcome);
        }

        /// <summary>Records SetBannerAsync.</summary>
        /// <param name="id">The template.</param>
        /// <param name="bannerFileName">The stored file name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateBannerResult> SetBannerAsync(int id, string bannerFileName)
        {
            Calls.Add(nameof(SetBannerAsync));
            ReceivedId = id;
            ReceivedBannerFileName = bannerFileName;
            return Throws || SetBannerThrows ? throw new InvalidOperationException("test") : Task.FromResult(SetBannerOutcome);
        }

        /// <summary>Records UpdateTemplateAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Calls.Add(nameof(UpdateTemplateAsync));
            ReceivedId = input.Id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records SetForAllParishesAsync.</summary>
        /// <param name="templateId">The template.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateSaveResult> SetForAllParishesAsync(int templateId)
        {
            Calls.Add(nameof(SetForAllParishesAsync));
            ReceivedId = templateId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteTemplateAsync.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateBannerResult> DeleteTemplateAsync(int id)
        {
            Calls.Add(nameof(DeleteTemplateAsync));
            ReceivedId = id;
            return Throws || DeleteThrows ? throw new InvalidOperationException("test") : Task.FromResult(DeleteOutcome);
        }

        /// <summary>Records RemoveBannerAsync.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateBannerResult> RemoveBannerAsync(int id)
        {
            Calls.Add(nameof(RemoveBannerAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(RemoveBannerOutcome);
        }

        /// <summary>Records ClearForAllParishesAsync.</summary>
        /// <param name="templateId">The template.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateTemplateSaveResult> ClearForAllParishesAsync(int templateId)
        {
            Calls.Add(nameof(ClearForAllParishesAsync));
            ReceivedId = templateId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
