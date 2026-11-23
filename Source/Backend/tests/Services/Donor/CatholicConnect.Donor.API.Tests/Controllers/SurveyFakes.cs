namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of SurveyController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSurveyService: RecordingFake, ISurveyService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(SurveyQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetEventPickerAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventPickerAsync()
        {
            return Record(nameof(GetEventPickerAsync));
        }

        /// <summary>Records GetDefaultSurveyEventsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDefaultSurveyEventsAsync(SurveyQueryDTO query)
        {
            return Record(nameof(GetDefaultSurveyEventsAsync), query);
        }

        /// <summary>Records GetDefaultAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDefaultAsync()
        {
            return Record(nameof(GetDefaultAsync));
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(SurveyKeyDTO key)
        {
            return Record(nameof(GetByIdAsync), key);
        }

        /// <summary>Records GetImageAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImageAsync(SurveyKeyDTO key)
        {
            return Record(nameof(GetImageAsync), key);
        }

        /// <summary>Records CreateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(SurveyCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }

        /// <summary>Records UploadImageAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadImageAsync(SurveyImageDTO input)
        {
            return Record(nameof(UploadImageAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(SurveyUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(SurveyKeyDTO key)
        {
            return Record(nameof(DeleteAsync), key);
        }
    }

    /// <summary>
    /// Records the calls of SurveySettingController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSurveySettingService: RecordingFake, ISurveySettingService
    {
        /// <summary>Records GetAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAsync()
        {
            return Record(nameof(GetAsync));
        }

        /// <summary>Records SaveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAsync(SurveySettingDTO input)
        {
            return Record(nameof(SaveAsync), input);
        }
    }

    /// <summary>
    /// Records the calls of SurveyAnswerController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSurveyAnswerService: RecordingFake, ISurveyAnswerService
    {
        /// <summary>Records GetForEventAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetForEventAsync(SurveyEventDTO key)
        {
            return Record(nameof(GetForEventAsync), key);
        }

        /// <summary>Records GetMineAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMineAsync(SurveyQueryDTO query)
        {
            return Record(nameof(GetMineAsync), query);
        }

        /// <summary>Records GetMyAnswersAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyAnswersAsync(SurveyAnswerKeyDTO key)
        {
            return Record(nameof(GetMyAnswersAsync), key);
        }

        /// <summary>Records SaveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAsync(SurveyAnswerSaveDTO input)
        {
            return Record(nameof(SaveAsync), input);
        }
    }
}
