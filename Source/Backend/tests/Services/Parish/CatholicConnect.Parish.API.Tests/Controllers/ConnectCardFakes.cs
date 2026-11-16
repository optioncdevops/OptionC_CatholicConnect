namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IConnectCardService: every method answers with the same configured ResultArgs and records its name, its argument and, for the
    /// gallery image read and removal, the card.
    /// </summary>
    public sealed class FakeConnectCardService: IConnectCardService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the image identifier for the gallery image read and removal), or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the card received by the last gallery image read or removal, or null for the other methods.</summary>
        public int? LastCardId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="cardId">The card of a gallery image read or removal, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument, int? cardId = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastCardId = cardId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetConnectCardsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConnectCardsAsync(ConnectCardQueryDTO query)
        {
            return Record(nameof(GetConnectCardsAsync), query);
        }

        /// <summary>Records GetConnectCardAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConnectCardAsync(int id)
        {
            return Record(nameof(GetConnectCardAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records GetBackgroundAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBackgroundAsync(int id)
        {
            return Record(nameof(GetBackgroundAsync), id);
        }

        /// <summary>Records GetImageAsync.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImageAsync(int cardId, int imageId)
        {
            return Record(nameof(GetImageAsync), imageId, cardId);
        }

        /// <summary>Records AddConnectCardAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddConnectCardAsync(ConnectCardDTO input)
        {
            return Record(nameof(AddConnectCardAsync), input);
        }

        /// <summary>Records AddImageAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddImageAsync(ConnectCardImageDTO input)
        {
            return Record(nameof(AddImageAsync), input);
        }

        /// <summary>Records UpdateConnectCardAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateConnectCardAsync(ConnectCardUpdateDTO input)
        {
            return Record(nameof(UpdateConnectCardAsync), input);
        }

        /// <summary>Records DeleteConnectCardAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteConnectCardAsync(int id)
        {
            return Record(nameof(DeleteConnectCardAsync), id);
        }

        /// <summary>Records RemoveImageAsync.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveImageAsync(int cardId, int imageId)
        {
            return Record(nameof(RemoveImageAsync), imageId, cardId);
        }
    }
}
