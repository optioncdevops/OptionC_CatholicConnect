namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of INewsletterService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeNewsletterService: INewsletterService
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
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetNewslettersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNewslettersAsync(NewsletterQueryDTO query)
        {
            return Record(nameof(GetNewslettersAsync), query);
        }

        /// <summary>Records GetNewsletterAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNewsletterAsync(int id)
        {
            return Record(nameof(GetNewsletterAsync), id);
        }

        /// <summary>Records GetNewsletterFileAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNewsletterFileAsync(int id)
        {
            return Record(nameof(GetNewsletterFileAsync), id);
        }

        /// <summary>Records AddNewsletterAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddNewsletterAsync(NewsletterDTO input)
        {
            return Record(nameof(AddNewsletterAsync), input);
        }

        /// <summary>Records UpdateNewsletterAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateNewsletterAsync(NewsletterUpdateDTO input)
        {
            return Record(nameof(UpdateNewsletterAsync), input);
        }

        /// <summary>Records DeleteNewsletterAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteNewsletterAsync(int id)
        {
            return Record(nameof(DeleteNewsletterAsync), id);
        }
    }
}
