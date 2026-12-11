namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Job
{
    /// <summary>
    /// One option of a Yes / No, single choice or multiple choice question (PHASE.md JP1b section 3, Option). Serialised into the @Questions JSON with these property
    /// names (JobPortal.fn_FormQuestionOption reads $.Id, $.Text and $.IsScreenOut).
    /// </summary>
    public class FormOptionDTO
    {
        /// <summary>
        /// Gets or sets the id of an option the form already has (sent back so the option keeps its row), or null for a new option.
        /// </summary>
        public int? Id { get; set; }

        /// <summary>
        /// Gets or sets the option text (1 to 150 characters, unique within the question; a Yes / No question's texts are set by the server).
        /// </summary>
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether choosing this option marks the applicant "Not qualified" for the poster (JP4).
        /// </summary>
        public bool IsScreenOut { get; set; }
    }

    /// <summary>
    /// One question of an application form or a form template (PHASE.md JP1b section 3, Question). Serialised into the @Questions JSON with these property names
    /// (JobPortal.fn_FormQuestion reads $.Id, $.Kind, $.Text, $.HelpText, $.IsRequired and $.Options).
    /// </summary>
    public class FormQuestionDTO
    {
        /// <summary>
        /// Gets or sets the id of a question the job's form already has (sent back so it keeps its row and, once locked, its answers), or null for a new question.
        /// A form template ignores it.
        /// </summary>
        public int? Id { get; set; }

        /// <summary>
        /// Gets or sets the kind (QuestionKind 1 to 9).
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the question text (1 to 300 characters).
        /// </summary>
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets the help text shown under the question (up to 500 characters), or null.
        /// </summary>
        public string? HelpText { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the seeker must answer the question.
        /// </summary>
        public bool IsRequired { get; set; }

        /// <summary>
        /// Gets or sets the options: two for Yes / No, 2 to 20 for single and multiple choice, none for the other kinds.
        /// </summary>
        public List<FormOptionDTO> Options { get; set; } = [];
    }

    /// <summary>
    /// The question set shared by the job's form and a form template: the array order is the order of the questions (at most 20).
    /// </summary>
    public class FormQuestionsDTO
    {
        /// <summary>
        /// Gets or sets the questions, in the order the seeker sees them.
        /// </summary>
        public List<FormQuestionDTO> Questions { get; set; } = [];

        /// <summary>
        /// Writes the questions as the @Questions JSON array the procedures read (System.Text.Json, the property names of FormQuestionDTO and FormOptionDTO), with
        /// the question, help and option texts trimmed of tab, line feed, carriage return and space (ConversionHelper.TrimSqlWhitespace), the same characters
        /// JobPortal.fn_FormQuestion and fn_FormQuestionOption trim (script 695). The question set of the request is not changed.
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(Questions.Select(question => new FormQuestionDTO
            {
                Id = question.Id,
                Kind = question.Kind,
                Text = ConversionHelper.TrimSqlWhitespace(question.Text),
                HelpText = ConversionHelper.TrimSqlWhitespace(question.HelpText),
                IsRequired = question.IsRequired,
                Options = [.. (question.Options ?? []).Select(option => new FormOptionDTO { Id = option.Id, Text = ConversionHelper.TrimSqlWhitespace(option.Text), IsScreenOut = option.IsScreenOut })]
            }));
        }
    }

    /// <summary>
    /// Input DTO of JobController.SaveJobForm: the job and its whole question set, which replaces the one stored. The résumé and cover-letter modes are saved
    /// with the job (SaveJob, UpdateJob), not here.
    /// </summary>
    public class JobFormDTO: FormQuestionsDTO
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int JobId { get; set; }
    }
}
