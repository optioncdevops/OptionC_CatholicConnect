namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of INewsService (DPCommon): every method answers with the same configured ResultArgs and records its name, the portal and the arguments.
    /// </summary>
    public sealed class FakeNewsService: INewsService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last call.</summary>
        public NewsPortal? LastPortal { get; private set; }

        /// <summary>Gets the arguments received by the last call, after the feature.</summary>
        public object?[] LastArguments { get; private set; } = [];

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="portal">The portal.</param>
        /// <param name="arguments">The other arguments.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, NewsPortal portal, params object?[] arguments)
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
        public Task<ResultArgs> GetListAsync(NewsPortal portal, NewsQueryDTO query)
        {
            return Record(nameof(GetListAsync), portal, query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(NewsPortal portal, int id)
        {
            return Record(nameof(GetByIdAsync), portal, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(NewsPortal portal)
        {
            return Record(nameof(GetOptionsAsync), portal);
        }

        /// <summary>Records GetBannerAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsId">The item.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBannerAsync(NewsPortal portal, int newsId)
        {
            return Record(nameof(GetBannerAsync), portal, newsId);
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFileAsync(NewsPortal portal, int newsId, int fileId)
        {
            return Record(nameof(GetFileAsync), portal, newsId, fileId);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(NewsPortal portal, NewsDTO input)
        {
            return Record(nameof(AddAsync), portal, input);
        }

        /// <summary>Records UploadBannerAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The item and the image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadBannerAsync(NewsPortal portal, NewsBannerUploadDTO input)
        {
            return Record(nameof(UploadBannerAsync), portal, input);
        }

        /// <summary>Records UploadFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The item, the kind and the file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadFileAsync(NewsPortal portal, NewsFileUploadDTO input)
        {
            return Record(nameof(UploadFileAsync), portal, input);
        }

        /// <summary>Records ConvertEventAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The event and the category.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConvertEventAsync(NewsPortal portal, NewsConvertEventDTO input)
        {
            return Record(nameof(ConvertEventAsync), portal, input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(NewsPortal portal, NewsUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), portal, input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(NewsPortal portal, int id)
        {
            return Record(nameof(DeleteAsync), portal, id);
        }

        /// <summary>Records RemoveBannerAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsId">The item.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveBannerAsync(NewsPortal portal, int newsId)
        {
            return Record(nameof(RemoveBannerAsync), portal, newsId);
        }

        /// <summary>Records DeleteFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteFileAsync(NewsPortal portal, int newsId, int fileId)
        {
            return Record(nameof(DeleteFileAsync), portal, newsId, fileId);
        }
    }
}