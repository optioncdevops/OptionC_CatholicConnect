namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IParishCalendarService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeParishCalendarService: IParishCalendarService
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

        /// <summary>Records GetCalendarAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCalendarAsync(ParishCalendarQueryDTO query)
        {
            return Record(nameof(GetCalendarAsync), query);
        }

        /// <summary>Records GetCategoriesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCategoriesAsync()
        {
            return Record(nameof(GetCategoriesAsync), null);
        }

        /// <summary>Records GetCalendarItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCalendarItemAsync(int id)
        {
            return Record(nameof(GetCalendarItemAsync), id);
        }

        /// <summary>Records AddCalendarItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCalendarItemAsync(CalendarItemDTO input)
        {
            return Record(nameof(AddCalendarItemAsync), input);
        }

        /// <summary>Records UpdateCalendarItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCalendarItemAsync(CalendarItemUpdateDTO input)
        {
            return Record(nameof(UpdateCalendarItemAsync), input);
        }

        /// <summary>Records DeleteCalendarItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCalendarItemAsync(int id)
        {
            return Record(nameof(DeleteCalendarItemAsync), id);
        }
    }
}
