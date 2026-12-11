namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of the five staff content repositories of slice 5b: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakeStaffContentRepository: IParishDailyReadingRepository, IParishReadingPlanRepository, IParishNovenaRepository, ILiturgicalDayRepository, ICatholicResourceRepository
    {
        /// <summary>Gets or sets the Result of a save and of a delete.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether the plan reading finds nothing.</summary>
        public bool PlanMissing { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, T value)
        {
            Calls.Add(name);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(value);
        }

        /// <summary>Records GetParishDailyReadingsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one row.</returns>
        public Task<PagedResult<ParishDailyReadingListResult>> GetParishDailyReadingsAsync(ParishDailyReadingQueryDTO query)
        {
            return Record(nameof(GetParishDailyReadingsAsync), new PagedResult<ParishDailyReadingListResult> { Items = [new ParishDailyReadingListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records SaveParishDailyReadingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveParishDailyReadingAsync(ParishDailyReadingDTO input)
        {
            return Record(nameof(SaveParishDailyReadingAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteParishDailyReadingAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteParishDailyReadingAsync(int id)
        {
            return Record(nameof(DeleteParishDailyReadingAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetParishReadingPlansAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one row.</returns>
        public Task<PagedResult<ParishReadingPlanListResult>> GetParishReadingPlansAsync(ParishReadingPlanQueryDTO query)
        {
            return Record(nameof(GetParishReadingPlansAsync), new PagedResult<ParishReadingPlanListResult> { Items = [new ParishReadingPlanListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records SaveParishReadingPlanAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveParishReadingPlanAsync(ParishReadingPlanDTO input)
        {
            return Record(nameof(SaveParishReadingPlanAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteParishReadingPlanAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteParishReadingPlanAsync(int id)
        {
            return Record(nameof(DeleteParishReadingPlanAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetParishNovenasAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one row.</returns>
        public Task<PagedResult<ParishNovenaListResult>> GetParishNovenasAsync(ParishNovenaQueryDTO query)
        {
            return Record(nameof(GetParishNovenasAsync), new PagedResult<ParishNovenaListResult> { Items = [new ParishNovenaListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records SaveParishNovenaAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveParishNovenaAsync(ParishNovenaDTO input)
        {
            return Record(nameof(SaveParishNovenaAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteParishNovenaAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteParishNovenaAsync(int id)
        {
            return Record(nameof(DeleteParishNovenaAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetLiturgicalDaysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one row.</returns>
        public Task<PagedResult<LiturgicalDayListResult>> GetLiturgicalDaysAsync(LiturgicalDayQueryDTO query)
        {
            return Record(nameof(GetLiturgicalDaysAsync), new PagedResult<LiturgicalDayListResult> { Items = [new LiturgicalDayListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records SaveLiturgicalDayAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveLiturgicalDayAsync(LiturgicalDayDTO input)
        {
            return Record(nameof(SaveLiturgicalDayAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteLiturgicalDayAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteLiturgicalDayAsync(int id)
        {
            return Record(nameof(DeleteLiturgicalDayAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetCatholicResourcesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one row.</returns>
        public Task<PagedResult<CatholicResourceListResult>> GetCatholicResourcesAsync(CatholicResourceQueryDTO query)
        {
            return Record(nameof(GetCatholicResourcesAsync), new PagedResult<CatholicResourceListResult> { Items = [new CatholicResourceListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records SaveCatholicResourceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveCatholicResourceAsync(CatholicResourceDTO input)
        {
            return Record(nameof(SaveCatholicResourceAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteCatholicResourceAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteCatholicResourceAsync(int id)
        {
            return Record(nameof(DeleteCatholicResourceAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Gets or sets the stored file name the resource named before a file change (empty when none).</summary>
        public string PreviousStoredFileName { get; set; } = string.Empty;

        /// <summary>Gets the last input of SetCatholicResourceFileAsync.</summary>
        public CatholicResourceFileSaveDTO? LastFile { get; private set; }

        /// <summary>Records SetCatholicResourceFileAsync and keeps its input.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome and previous stored file name.</returns>
        public Task<CatholicResourceFileResult> SetCatholicResourceFileAsync(CatholicResourceFileSaveDTO input)
        {
            LastFile = input;
            return Record(nameof(SetCatholicResourceFileAsync), new CatholicResourceFileResult { Result = Outcome, PreviousStoredFileName = PreviousStoredFileName });
        }

        /// <summary>Records ClearCatholicResourceFileAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome and previous stored file name.</returns>
        public Task<CatholicResourceFileResult> ClearCatholicResourceFileAsync(int id)
        {
            return Record(nameof(ClearCatholicResourceFileAsync), new CatholicResourceFileResult { Result = Outcome, PreviousStoredFileName = PreviousStoredFileName });
        }

        /// <summary>Records GetParishReadingPlanAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>A plan with one passage, or null when configured.</returns>
        public Task<ParishReadingPlanDetailResult?> GetParishReadingPlanAsync(int id)
        {
            return Record(nameof(GetParishReadingPlanAsync), PlanMissing ? null : new ParishReadingPlanDetailResult { Id = id, Items = [new ParishReadingPlanItemResult { Position = 1, Reference = "Mark 1" }] });
        }
    }
}
