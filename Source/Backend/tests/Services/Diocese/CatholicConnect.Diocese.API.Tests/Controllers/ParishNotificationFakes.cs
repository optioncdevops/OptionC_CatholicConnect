namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IParishNotificationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeParishNotificationService: RecordingFake, IParishNotificationService
    {
        /// <summary>Records GetParishNotificationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishNotificationListAsync(ParishNotificationQueryDTO query)
        {
            return Record(nameof(GetParishNotificationListAsync), query);
        }

        /// <summary>Records GetParishNotificationByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishNotificationByIdAsync(int id)
        {
            return Record(nameof(GetParishNotificationByIdAsync), id);
        }

        /// <summary>Records GetParishNotificationOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishNotificationOptionsAsync()
        {
            return Record(nameof(GetParishNotificationOptionsAsync));
        }

        /// <summary>Records AddParishNotificationAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddParishNotificationAsync(ParishNotificationDTO input)
        {
            return Record(nameof(AddParishNotificationAsync), input);
        }

        /// <summary>Records CancelParishNotificationAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelParishNotificationAsync(ParishNotificationCancelDTO input)
        {
            return Record(nameof(CancelParishNotificationAsync), input);
        }
    }
}
