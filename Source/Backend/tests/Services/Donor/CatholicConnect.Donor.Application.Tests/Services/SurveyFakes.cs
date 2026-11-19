namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory ISurveyRepository: answers the configured outcome, survey and image name, records every call and input, and can throw.
    /// </summary>
    public sealed class FakeSurveyRepository: ISurveyRepository
    {
        /// <summary>Gets or sets the outcome code of a write.</summary>
        public int Outcome { get; set; } = (int)SurveyOutcome.Done;

        /// <summary>Gets or sets the survey of GetByIdAsync, or null.</summary>
        public SurveyDetailResult? Survey { get; set; } = new() { SurveyId = 4, SurveyTitle = "Retreat" };

        /// <summary>Gets or sets the stored image name of a read, or null.</summary>
        public string? ImageName { get; set; }

        /// <summary>Gets or sets the previous image name answered by SetImageAsync.</summary>
        public string? PreviousImage { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<SurveyListResult>> GetListAsync(SurveyQueryDTO query)
        {
            Seen(nameof(GetListAsync), query);
            return Task.FromResult(new PagedResult<SurveyListResult>());
        }

        /// <summary>Answers one event.</summary>
        /// <returns>The events.</returns>
        public Task<List<SurveyEventResult>> GetEventPickerAsync()
        {
            Seen(nameof(GetEventPickerAsync), null);
            return Task.FromResult(new List<SurveyEventResult> { new() { EventId = 27, EventName = "Retreat" } });
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DefaultSurveyEventResult>> GetDefaultSurveyEventsAsync(SurveyQueryDTO query)
        {
            Seen(nameof(GetDefaultSurveyEventsAsync), query);
            return Task.FromResult(new PagedResult<DefaultSurveyEventResult>());
        }

        /// <summary>Answers survey 2.</summary>
        /// <returns>The id row.</returns>
        public Task<DefaultSurveyResult> GetDefaultAsync()
        {
            Seen(nameof(GetDefaultAsync), null);
            return Task.FromResult(new DefaultSurveyResult { SurveyId = 2 });
        }

        /// <summary>Answers the configured survey.</summary>
        /// <param name="key">The survey.</param>
        /// <returns>The survey, or null.</returns>
        public Task<SurveyDetailResult?> GetByIdAsync(SurveyKeyDTO key)
        {
            Seen(nameof(GetByIdAsync), key);
            return Task.FromResult(Survey);
        }

        /// <summary>Answers the configured image name.</summary>
        /// <param name="key">The survey.</param>
        /// <returns>The name row, or null.</returns>
        public Task<StoredFileResult?> GetImageFileNameAsync(SurveyKeyDTO key)
        {
            Seen(nameof(GetImageFileNameAsync), key);
            return Task.FromResult(ImageName is null ? null : new StoredFileResult { FileName = ImageName });
        }

        /// <summary>Answers the configured outcome with id 40 on Done.</summary>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        public Task<SurveySaveResult> CreateAsync(SurveyCreateDTO input)
        {
            Seen(nameof(CreateAsync), input);
            return Task.FromResult(new SurveySaveResult { Outcome = Outcome, SurveyId = Outcome == (int)SurveyOutcome.Done ? 40 : 0 });
        }

        /// <summary>Answers the configured outcome and previous name.</summary>
        /// <param name="surveyId">The survey.</param>
        /// <param name="fileName">The stored name.</param>
        /// <returns>The outcome row.</returns>
        public Task<SurveyImageSetResult> SetImageAsync(int surveyId, string fileName)
        {
            Seen(nameof(SetImageAsync), fileName);
            return Task.FromResult(new SurveyImageSetResult { Outcome = Outcome, PreviousFileName = PreviousImage });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        public Task<OutcomeResult> UpdateAsync(SurveyUpdateDTO input)
        {
            Seen(nameof(UpdateAsync), input);
            return Task.FromResult(new OutcomeResult { Outcome = Outcome });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="key">The survey.</param>
        /// <returns>The outcome row.</returns>
        public Task<OutcomeResult> DeleteAsync(SurveyKeyDTO key)
        {
            Seen(nameof(DeleteAsync), key);
            return Task.FromResult(new OutcomeResult { Outcome = Outcome });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }

    /// <summary>
    /// In-memory ISurveySettingRepository and ISurveyAnswerRepository: answer the configured outcome and rows, record every call and can throw.
    /// </summary>
    public sealed class FakeSurveyAnswerRepository: ISurveyAnswerRepository, ISurveySettingRepository
    {
        /// <summary>Gets or sets the outcome code of a write.</summary>
        public int Outcome { get; set; } = (int)SurveyOutcome.Done;

        /// <summary>Gets or sets the offer of GetForEventAsync, or null for an event the caller may not see.</summary>
        public SurveyOfferResult? Offer { get; set; } = new() { EventId = 27, Survey = new SurveyToAnswerResult { SurveyId = 4, EventId = 27 } };

        /// <summary>Gets or sets the answers of GetMyAnswersAsync, or null.</summary>
        public SurveyToAnswerResult? Answers { get; set; } = new() { SurveyId = 4, EventId = 27 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Answers the configured offer.</summary>
        /// <param name="key">The event.</param>
        /// <returns>The offer.</returns>
        public Task<SurveyOfferResult?> GetForEventAsync(SurveyEventDTO key)
        {
            Seen(nameof(GetForEventAsync));
            return Task.FromResult(Offer);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<SurveyHeaderResult>> GetMineAsync(SurveyQueryDTO query)
        {
            Seen(nameof(GetMineAsync));
            return Task.FromResult(new PagedResult<SurveyHeaderResult>());
        }

        /// <summary>Answers the configured answers.</summary>
        /// <param name="key">The survey and the event.</param>
        /// <returns>The answers.</returns>
        public Task<SurveyToAnswerResult?> GetMyAnswersAsync(SurveyAnswerKeyDTO key)
        {
            Seen(nameof(GetMyAnswersAsync));
            return Task.FromResult(Answers);
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The answers.</param>
        /// <returns>The outcome row.</returns>
        public Task<OutcomeResult> SaveAsync(SurveyAnswerSaveDTO input)
        {
            Seen(nameof(ISurveyAnswerRepository.SaveAsync));
            return Task.FromResult(new OutcomeResult { Outcome = Outcome });
        }

        /// <summary>Answers both kinds enabled.</summary>
        /// <returns>The settings.</returns>
        public Task<SurveySettingResult> GetAsync()
        {
            Seen(nameof(GetAsync));
            return Task.FromResult(new SurveySettingResult { IsDefaultEnabled = true, IsEventEnabled = true });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome row.</returns>
        public Task<OutcomeResult> SaveAsync(SurveySettingDTO input)
        {
            Seen(nameof(ISurveySettingRepository.SaveAsync));
            return Task.FromResult(new OutcomeResult { Outcome = Outcome });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        private void Seen(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
