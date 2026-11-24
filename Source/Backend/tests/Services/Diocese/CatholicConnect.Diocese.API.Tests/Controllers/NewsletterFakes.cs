namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of INewsletterService (DPCommon): every method answers with the same configured ResultArgs and records its name, the portal and the arguments.
    /// </summary>
    public sealed class FakeNewsletterService: INewsletterService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last call.</summary>
        public NewsletterPortal? LastPortal { get; private set; }

        /// <summary>Gets the arguments received by the last call, after the portal.</summary>
        public object?[] LastArguments { get; private set; } = [];

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="portal">The portal.</param>
        /// <param name="arguments">The other arguments.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, NewsletterPortal portal, params object?[] arguments)
        {
            Calls.Add(name);
            LastPortal = portal;
            LastArguments = arguments;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(NewsletterPortal portal, NewsletterQueryDTO query)
        {
            return Record(nameof(GetListAsync), portal, query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(NewsletterPortal portal, int id)
        {
            return Record(nameof(GetByIdAsync), portal, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(NewsletterPortal portal)
        {
            return Record(nameof(GetOptionsAsync), portal);
        }

        /// <summary>Records GetCoverAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCoverAsync(NewsletterPortal portal, int newsletterId)
        {
            return Record(nameof(GetCoverAsync), portal, newsletterId);
        }

        /// <summary>Records GetIssueFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetIssueFileAsync(NewsletterPortal portal, int newsletterId)
        {
            return Record(nameof(GetIssueFileAsync), portal, newsletterId);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(NewsletterPortal portal, NewsletterDTO input)
        {
            return Record(nameof(AddAsync), portal, input);
        }

        /// <summary>Records UploadCoverAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The newsletter and the image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadCoverAsync(NewsletterPortal portal, NewsletterCoverUploadDTO input)
        {
            return Record(nameof(UploadCoverAsync), portal, input);
        }

        /// <summary>Records UploadIssueFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The newsletter and the file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadIssueFileAsync(NewsletterPortal portal, NewsletterIssueFileUploadDTO input)
        {
            return Record(nameof(UploadIssueFileAsync), portal, input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(NewsletterPortal portal, NewsletterUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), portal, input);
        }

        /// <summary>Records SetCurrentAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetCurrentAsync(NewsletterPortal portal, NewsletterCurrentDTO input)
        {
            return Record(nameof(SetCurrentAsync), portal, input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(NewsletterPortal portal, int id)
        {
            return Record(nameof(DeleteAsync), portal, id);
        }

        /// <summary>Records RemoveCoverAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveCoverAsync(NewsletterPortal portal, int newsletterId)
        {
            return Record(nameof(RemoveCoverAsync), portal, newsletterId);
        }

        /// <summary>Records DeleteIssueFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteIssueFileAsync(NewsletterPortal portal, int newsletterId)
        {
            return Record(nameof(DeleteIssueFileAsync), portal, newsletterId);
        }
    }
}
