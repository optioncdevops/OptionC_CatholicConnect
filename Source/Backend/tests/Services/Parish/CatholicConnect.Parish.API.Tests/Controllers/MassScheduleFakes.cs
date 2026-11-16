namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMassScheduleService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMassScheduleService: IMassScheduleService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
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

        /// <summary>Records GetChurchesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetChurchesAsync()
        {
            return Record(nameof(GetChurchesAsync), null);
        }

        /// <summary>Records GetScheduleAsync.</summary>
        /// <param name="churchId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetScheduleAsync(int churchId)
        {
            return Record(nameof(GetScheduleAsync), churchId);
        }

        /// <summary>Records GetMassScheduleAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMassScheduleAsync(int id)
        {
            return Record(nameof(GetMassScheduleAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records GetPlacesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPlacesAsync()
        {
            return Record(nameof(GetPlacesAsync), null);
        }

        /// <summary>Records AddMassScheduleAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMassScheduleAsync(MassScheduleDTO input)
        {
            return Record(nameof(AddMassScheduleAsync), input);
        }

        /// <summary>Records SavePlaceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePlaceAsync(MassPlaceDTO input)
        {
            return Record(nameof(SavePlaceAsync), input);
        }

        /// <summary>Records UpdateMassScheduleAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMassScheduleAsync(MassScheduleUpdateDTO input)
        {
            return Record(nameof(UpdateMassScheduleAsync), input);
        }

        /// <summary>Records DeleteMassScheduleAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMassScheduleAsync(int id)
        {
            return Record(nameof(DeleteMassScheduleAsync), id);
        }

        /// <summary>Records DeletePlaceAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePlaceAsync(int id)
        {
            return Record(nameof(DeletePlaceAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ILiturgyCalendarService: the method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeLiturgyCalendarService: ILiturgyCalendarService
    {
        /// <summary>Gets or sets the answer of the method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetCalendarAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCalendarAsync(LiturgyCalendarQueryDTO query)
        {
            Calls.Add(nameof(GetCalendarAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }
    }
}
