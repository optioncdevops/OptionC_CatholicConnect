namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IConnectCardRepository: configured answers, a throw switch and a record of the calls, the arguments, the card of the gallery image
    /// calls and the stored background sent.
    /// </summary>
    public sealed class FakeConnectCardRepository: IConnectCardRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<ConnectCardListResult> Page { get; set; } = new() { Items = [new ConnectCardListResult { Id = 5, TypeId = ConnectCardLimits.PageCardTypeId, Name = "Welcome", CanEdit = true }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the card answered by GetByIdAsync.</summary>
        public ConnectCardResult? Card { get; set; } = new() { Id = 5, TypeId = ConnectCardLimits.GalleryCardTypeId, Name = "Welcome", Audiences = [new LookupResult { Id = 4, Name = "Catechist" }], Images = [new ConnectCardImageResult { Id = 9, OriginalFileName = "a.png" }] };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public ConnectCardOptionsResult Options { get; set; } = new() { Types = [new LookupResult { Id = 1, Name = "Page Card" }], Roles = [new LookupResult { Id = 4, Name = "Catechist" }] };

        /// <summary>Gets or sets the file answered by GetBackgroundFileAsync.</summary>
        public ConnectCardFileResult? Background { get; set; }

        /// <summary>Gets or sets the file answered by GetImageFileAsync.</summary>
        public ConnectCardFileResult? ImageFile { get; set; }

        /// <summary>Gets or sets the outcome answered by AddAsync and UpdateAsync.</summary>
        public ConnectCardSaveResult Outcome { get; set; } = new() { Result = (int)ConnectCardSaveStatus.Done };

        /// <summary>Gets or sets the outcome answered by AddImageAsync and DeleteAsync.</summary>
        public ConnectCardOutcomeResult RowOutcome { get; set; } = new() { Result = (int)ConnectCardSaveStatus.Done };

        /// <summary>Gets or sets the outcome answered by RemoveImageAsync.</summary>
        public ConnectCardImageDeleteResult RemoveOutcome { get; set; } = new() { Result = (int)ConnectCardSaveStatus.Done, StoredFileName = "old.png" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the image identifier for the gallery image read and removal).</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the card received by the last gallery image read or removal, or null for the other methods.</summary>
        public int? ReceivedCardId { get; private set; }

        /// <summary>Gets the stored background received by the last add or update, or null.</summary>
        public ConnectCardFileDTO? ReceivedBackground { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <param name="cardId">The card of a gallery image read or removal, or null.</param>
        /// <param name="background">The stored background received, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer, int? cardId = null, ConnectCardFileDTO? background = null)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            ReceivedCardId = cardId;
            ReceivedBackground = background;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the identifier and returns the configured card.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured card.</returns>
        public Task<ConnectCardResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Card);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ConnectCardListResult>> GetListAsync(ConnectCardQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<ConnectCardOptionsResult> GetOptionsAsync()
        {
            return Answer(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records the card and the image and returns the configured file.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The configured file.</returns>
        public Task<ConnectCardFileResult?> GetImageFileAsync(int cardId, int imageId)
        {
            return Answer(nameof(GetImageFileAsync), imageId, ImageFile, cardId);
        }

        /// <summary>Records the identifier and returns the configured background.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured background.</returns>
        public Task<ConnectCardFileResult?> GetBackgroundFileAsync(int id)
        {
            return Answer(nameof(GetBackgroundFileAsync), id, Background);
        }

        /// <summary>Records the form and the stored background and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="background">The stored background, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ConnectCardSaveResult> AddAsync(ConnectCardDTO input, ConnectCardFileDTO? background)
        {
            return Answer(nameof(AddAsync), input, Outcome, background: background);
        }

        /// <summary>Records the stored image and returns the configured row outcome.</summary>
        /// <param name="input">The card, the file names and the size.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ConnectCardOutcomeResult> AddImageAsync(ConnectCardImageSaveDTO input)
        {
            return Answer(nameof(AddImageAsync), input, RowOutcome);
        }

        /// <summary>Records the form and the stored background and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="background">The new stored background, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ConnectCardSaveResult> UpdateAsync(ConnectCardUpdateDTO input, ConnectCardFileDTO? background)
        {
            return Answer(nameof(UpdateAsync), input, Outcome, background: background);
        }

        /// <summary>Records the identifier and returns the configured row outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ConnectCardOutcomeResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, RowOutcome);
        }

        /// <summary>Records the card and the image and returns the configured removal outcome.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ConnectCardImageDeleteResult> RemoveImageAsync(int cardId, int imageId)
        {
            return Answer(nameof(RemoveImageAsync), imageId, RemoveOutcome, cardId);
        }
    }
}
