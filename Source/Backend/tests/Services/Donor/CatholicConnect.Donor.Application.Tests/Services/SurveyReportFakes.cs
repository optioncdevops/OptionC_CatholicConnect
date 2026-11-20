namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory ISurveyReportRepository and ISurveyShareRepository: answer the configured rows and outcomes, record every input (the share saves,
    /// the hashes received) and can throw.
    /// </summary>
    public sealed class FakeSurveyReportRepository: ISurveyReportRepository, ISurveyShareRepository
    {
        /// <summary>Gets or sets a value indicating whether the survey is in scope.</summary>
        public bool InScope { get; set; } = true;

        /// <summary>Gets or sets the outcome code of the recipients and the share.</summary>
        public int Outcome { get; set; } = (int)SurveyOutcome.Done;

        /// <summary>Gets or sets the new recipients of a share.</summary>
        public List<int> Recipients { get; set; } = [7, 8];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the share saves received.</summary>
        public List<SurveyShareSaveDTO> Saves { get; } = [];

        /// <summary>Gets the token hashes received by a resolve or an open.</summary>
        public List<string> Hashes { get; } = [];

        /// <summary>Answers one survey.</summary>
        /// <returns>The surveys.</returns>
        public Task<List<SurveyReportSurveyResult>> GetSurveysAsync()
        {
            Seen();
            return Task.FromResult(new List<SurveyReportSurveyResult> { new() { SurveyId = 4, SurveyTitle = "Retreat" } });
        }

        /// <summary>Answers a summary when in scope.</summary>
        /// <param name="filter">The filter.</param>
        /// <returns>The summary, or null.</returns>
        public Task<SurveyReportSummaryResult?> GetSummaryAsync(SurveyReportFilterDTO filter)
        {
            Seen();
            return Task.FromResult(InScope ? new SurveyReportSummaryResult { SurveyId = 4, SurveyTitle = "Retreat" } : null);
        }

        /// <summary>Answers an empty page when in scope.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page, or null.</returns>
        public Task<PagedResult<SurveyRespondentResult>?> GetRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            Seen();
            return Task.FromResult(InScope ? new PagedResult<SurveyRespondentResult>() : null);
        }

        /// <summary>Answers the export rows of a two-question survey with one respondent when in scope.</summary>
        /// <param name="filter">The filter.</param>
        /// <returns>The rows, or null.</returns>
        public Task<SurveyReportExportResult?> GetExportAsync(SurveyReportFilterDTO filter)
        {
            Seen();
            var export = new SurveyReportExportResult
            {
                SurveyId = 4,
                SurveyTitle = "Retreat",
                Questions =
                [
                    new SurveyReportQuestionResult { QuestionId = 1, QuestionText = "Comments", QuestionType = 1, AnsweredCount = 1 },
                    new SurveyReportQuestionResult { QuestionId = 2, QuestionText = "Venue", QuestionType = 2, AnsweredCount = 1, IsRemoved = true, Options = [new SurveyReportOptionResult { OptionId = 5, QuestionId = 2, OptionText = "Good", AnsweredCount = 1, Percentage = 100m }] }
                ],
                Respondents = [new SurveyRespondentResult { DonorId = 7, DonorName = "Test Donor", EventId = 27, EventName = "Retreat", Answers = [new SurveyGivenAnswerResult { QuestionId = 1, AnswerText = "Lovely" }, new SurveyGivenAnswerResult { QuestionId = 2, OptionIds = [5] }] }]
            };
            return Task.FromResult(InScope ? export : null);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<SurveyShareDonorResult>> GetDonorsAsync(SurveySharePickerQueryDTO query)
        {
            Seen();
            return Task.FromResult(new PagedResult<SurveyShareDonorResult>());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<SurveyShareGroupResult>> GetGroupsAsync(SurveySharePickerQueryDTO query)
        {
            Seen();
            return Task.FromResult(new PagedResult<SurveyShareGroupResult>());
        }

        /// <summary>Answers the configured outcome and recipients.</summary>
        /// <param name="input">The share.</param>
        /// <returns>The recipients.</returns>
        public Task<SurveyShareRecipientsResult> GetRecipientsAsync(SurveyShareDTO input)
        {
            Seen();
            return Task.FromResult(new SurveyShareRecipientsResult { Outcome = Outcome, DonorIds = Recipients });
        }

        /// <summary>Records the save and answers Done with the number of recipients.</summary>
        /// <param name="input">The share.</param>
        /// <returns>The outcome row.</returns>
        public Task<SurveyShareSaveResult> ShareAsync(SurveyShareSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen();
            Saves.Add(input);
            return Task.FromResult(new SurveyShareSaveResult { Outcome = (int)SurveyOutcome.Done, RecipientCount = input.Recipients.Count });
        }

        /// <summary>Records the hash and answers the names when in scope.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The names, or null.</returns>
        public Task<SurveyShareResolveResult?> ResolveAsync(string tokenHash)
        {
            Seen();
            Hashes.Add(tokenHash);
            return Task.FromResult(InScope ? new SurveyShareResolveResult { SurveyTitle = "Retreat", OrganizationName = "Org" } : null);
        }

        /// <summary>Records the hash and answers survey 4 of event 27 when in scope.</summary>
        /// <param name="tokenHash">The hash.</param>
        /// <returns>The survey, or null.</returns>
        public Task<SurveyShareOpenResult?> OpenAsync(string tokenHash)
        {
            Seen();
            Hashes.Add(tokenHash);
            return Task.FromResult(InScope ? new SurveyShareOpenResult { SurveyId = 4, EventId = 27 } : null);
        }

        /// <summary>Throws when configured.</summary>
        private void Seen()
        {
            if (Throws)
            {
                throw new InvalidOperationException(nameof(FakeSurveyReportRepository));
            }
        }
    }
}
