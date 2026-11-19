namespace CatholicConnect.Donor.Infrastructure.Models.Input.SurveyReport
{
    /// <summary>
    /// The survey and the filters of a report summary or export (legacy fetch-survey-report: the organisation from the browser, filters by CASE,
    /// defects 1 and 20). The scope (the Admin's organisation, the SuperAdmin's default survey) comes from the token.
    /// </summary>
    public class SurveyReportFilterDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the event, or null for every event in scope.</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the question, or null for every question (ignored by the export).</summary>
        public int? QuestionId { get; set; }
    }

    /// <summary>
    /// Query DTO of the respondents of a survey (Answered Details, the report's Name / Answer tables and the legacy fetch-options-values):
    /// paging, search (first or last name prefix), sort (name, event) and the filters; an option filter needs its question.
    /// </summary>
    public class SurveyRespondentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the event, or null.</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the question, or null.</summary>
        public int? QuestionId { get; set; }

        /// <summary>Gets or sets the option (of the question), or null.</summary>
        public int? OptionId { get; set; }
    }
}
