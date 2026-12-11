namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ILivestreamEventService, IParishVideoService and IAdorationHourService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePrayerContentServices: ILivestreamEventService, IParishVideoService, IAdorationHourService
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

        /// <summary>Records GetLivestreamEventsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLivestreamEventsAsync(LivestreamEventQueryDTO query)
        {
            return Record(nameof(GetLivestreamEventsAsync), query);
        }

        /// <summary>Records SaveLivestreamEventAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveLivestreamEventAsync(LivestreamEventDTO input)
        {
            return Record(nameof(SaveLivestreamEventAsync), input);
        }

        /// <summary>Records DeleteLivestreamEventAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteLivestreamEventAsync(int id)
        {
            return Record(nameof(DeleteLivestreamEventAsync), id);
        }

        /// <summary>Records GetParishVideosAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishVideosAsync(ParishVideoQueryDTO query)
        {
            return Record(nameof(GetParishVideosAsync), query);
        }

        /// <summary>Records SaveParishVideoAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveParishVideoAsync(ParishVideoDTO input)
        {
            return Record(nameof(SaveParishVideoAsync), input);
        }

        /// <summary>Records DeleteParishVideoAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishVideoAsync(int id)
        {
            return Record(nameof(DeleteParishVideoAsync), id);
        }

        /// <summary>Records GetAdorationHoursAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAdorationHoursAsync(AdorationHourQueryDTO query)
        {
            return Record(nameof(GetAdorationHoursAsync), query);
        }

        /// <summary>Records SaveAdorationHourAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAdorationHourAsync(AdorationHourDTO input)
        {
            return Record(nameof(SaveAdorationHourAsync), input);
        }

        /// <summary>Records DeleteAdorationHourAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAdorationHourAsync(int id)
        {
            return Record(nameof(DeleteAdorationHourAsync), id);
        }
    }
}
