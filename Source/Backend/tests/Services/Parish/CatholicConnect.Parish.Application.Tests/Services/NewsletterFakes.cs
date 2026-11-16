namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of INewsletterRepository: configured answers, a throw switch and a record of the calls, the arguments and the stored file sent.
    /// </summary>
    public sealed class FakeNewsletterRepository: INewsletterRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<NewsletterResult> Page { get; set; } = new() { Items = [new NewsletterResult { Id = 3, Name = "November Bulletin", DateFrom = new DateTime(2026, 11, 1), OriginalFileName = "bulletin.pdf", ContentType = ParishFilePaths.PdfContentType, SizeBytes = 11 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the newsletter answered by GetByIdAsync.</summary>
        public NewsletterResult? Newsletter { get; set; } = new() { Id = 3, Name = "November Bulletin", DateFrom = new DateTime(2026, 11, 1), OriginalFileName = "bulletin.pdf", ContentType = ParishFilePaths.PdfContentType, SizeBytes = 11 };

        /// <summary>Gets or sets the file answered by GetFileAsync.</summary>
        public NewsletterFileResult? File { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public NewsletterSaveResult Outcome { get; set; } = new() { Result = (int)NewsletterSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the query, the identifier or the form).</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the stored file received by the last add or update, or null.</summary>
        public NewsletterFileDTO? ReceivedFile { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <param name="file">The stored file received, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer, NewsletterFileDTO? file = null)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            ReceivedFile = file;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<NewsletterResult>> GetListAsync(NewsletterQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the identifier and returns the configured newsletter.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured newsletter.</returns>
        public Task<NewsletterResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Newsletter);
        }

        /// <summary>Records the identifier and returns the configured file.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file.</returns>
        public Task<NewsletterFileResult?> GetFileAsync(int id)
        {
            return Answer(nameof(GetFileAsync), id, File);
        }

        /// <summary>Records the form and the stored file and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="file">The stored file.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> AddAsync(NewsletterDTO input, NewsletterFileDTO file)
        {
            return Answer(nameof(AddAsync), input, Outcome, file);
        }

        /// <summary>Records the form and the stored file and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="file">The new stored file, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> UpdateAsync(NewsletterUpdateDTO input, NewsletterFileDTO? file)
        {
            return Answer(nameof(UpdateAsync), input, Outcome, file);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }
}
