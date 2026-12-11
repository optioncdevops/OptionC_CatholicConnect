namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the five staff content services of slice 5b: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeStaffContentServices: IParishDailyReadingService, IParishReadingPlanService, IParishNovenaService, ILiturgicalDayService, ICatholicResourceService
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

        /// <summary>Records GetParishDailyReadingsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishDailyReadingsAsync(ParishDailyReadingQueryDTO query)
        {
            return Record(nameof(GetParishDailyReadingsAsync), query);
        }

        /// <summary>Records SaveParishDailyReadingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveParishDailyReadingAsync(ParishDailyReadingDTO input)
        {
            return Record(nameof(SaveParishDailyReadingAsync), input);
        }

        /// <summary>Records DeleteParishDailyReadingAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishDailyReadingAsync(int id)
        {
            return Record(nameof(DeleteParishDailyReadingAsync), id);
        }

        /// <summary>Records GetParishReadingPlansAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishReadingPlansAsync(ParishReadingPlanQueryDTO query)
        {
            return Record(nameof(GetParishReadingPlansAsync), query);
        }

        /// <summary>Records SaveParishReadingPlanAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveParishReadingPlanAsync(ParishReadingPlanDTO input)
        {
            return Record(nameof(SaveParishReadingPlanAsync), input);
        }

        /// <summary>Records DeleteParishReadingPlanAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishReadingPlanAsync(int id)
        {
            return Record(nameof(DeleteParishReadingPlanAsync), id);
        }

        /// <summary>Records GetParishNovenasAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishNovenasAsync(ParishNovenaQueryDTO query)
        {
            return Record(nameof(GetParishNovenasAsync), query);
        }

        /// <summary>Records SaveParishNovenaAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveParishNovenaAsync(ParishNovenaDTO input)
        {
            return Record(nameof(SaveParishNovenaAsync), input);
        }

        /// <summary>Records DeleteParishNovenaAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishNovenaAsync(int id)
        {
            return Record(nameof(DeleteParishNovenaAsync), id);
        }

        /// <summary>Records GetLiturgicalDaysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLiturgicalDaysAsync(LiturgicalDayQueryDTO query)
        {
            return Record(nameof(GetLiturgicalDaysAsync), query);
        }

        /// <summary>Records SaveLiturgicalDayAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveLiturgicalDayAsync(LiturgicalDayDTO input)
        {
            return Record(nameof(SaveLiturgicalDayAsync), input);
        }

        /// <summary>Records DeleteLiturgicalDayAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteLiturgicalDayAsync(int id)
        {
            return Record(nameof(DeleteLiturgicalDayAsync), id);
        }

        /// <summary>Records GetCatholicResourcesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatholicResourcesAsync(CatholicResourceQueryDTO query)
        {
            return Record(nameof(GetCatholicResourcesAsync), query);
        }

        /// <summary>Records SaveCatholicResourceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveCatholicResourceAsync(CatholicResourceDTO input)
        {
            return Record(nameof(SaveCatholicResourceAsync), input);
        }

        /// <summary>Records DeleteCatholicResourceAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCatholicResourceAsync(int id)
        {
            return Record(nameof(DeleteCatholicResourceAsync), id);
        }

        /// <summary>Records UploadCatholicResourceFileAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadCatholicResourceFileAsync(CatholicResourceFileDTO input)
        {
            return Record(nameof(UploadCatholicResourceFileAsync), input);
        }

        /// <summary>Records DeleteCatholicResourceFileAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCatholicResourceFileAsync(int id)
        {
            return Record(nameof(DeleteCatholicResourceFileAsync), id);
        }

        /// <summary>Records GetParishReadingPlanAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishReadingPlanAsync(int id)
        {
            return Record(nameof(GetParishReadingPlanAsync), id);
        }
    }
}
