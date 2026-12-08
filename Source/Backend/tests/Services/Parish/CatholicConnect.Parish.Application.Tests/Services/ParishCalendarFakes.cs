namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishCalendarRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeParishCalendarRepository: IParishCalendarRepository
    {
        /// <summary>Gets or sets the entries answered by GetCalendarAsync.</summary>
        public List<ParishCalendarEntryResult> Entries { get; set; } = [new ParishCalendarEntryResult { SourceKind = 1, SourceId = 3, CategoryId = 2, Title = "Bible Study", StartDate = new DateTime(2026, 12, 10), EndDate = new DateTime(2026, 12, 10) }];

        /// <summary>Gets or sets the categories answered by GetCategoriesAsync.</summary>
        public List<CalendarCategoryResult> Categories { get; set; } = [new CalendarCategoryResult { Id = 2, Name = "Parish Activities", Tone = "info" }];

        /// <summary>Gets or sets the item answered by GetByIdAsync.</summary>
        public CalendarItemResult? Item { get; set; } = new() { Id = 3, CategoryId = 2, CategoryName = "Parish Activities", Title = "Bible Study" };

        /// <summary>Gets or sets the outcome answered by the add, update and delete.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and returns the answer, or throws.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        /// <param name="answer">The answer.</param>
        /// <returns>The answer.</returns>
        public Task<T> Record<T>(string name, object? argument, T answer)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the query and returns the configured entries.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The entries.</returns>
        public Task<List<ParishCalendarEntryResult>> GetCalendarAsync(ParishCalendarQueryDTO query)
        {
            return Record(nameof(GetCalendarAsync), query, Entries);
        }

        /// <summary>Records the call and returns the configured categories.</summary>
        /// <returns>The categories.</returns>
        public Task<List<CalendarCategoryResult>> GetCategoriesAsync()
        {
            return Record(nameof(GetCategoriesAsync), null, Categories);
        }

        /// <summary>Records the id and returns the configured item.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The item, or null.</returns>
        public Task<CalendarItemResult?> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id, Item);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<CalendarItemSaveResult> AddAsync(CalendarItemDTO input)
        {
            return Record(nameof(AddAsync), input, new CalendarItemSaveResult { Result = SaveResult });
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<CalendarItemSaveResult> UpdateAsync(CalendarItemUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, new CalendarItemSaveResult { Result = SaveResult });
        }

        /// <summary>Records the id and returns the configured outcome.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The outcome.</returns>
        public Task<CalendarItemSaveResult> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id, new CalendarItemSaveResult { Result = SaveResult });
        }
    }
}
