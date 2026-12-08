namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Job
{
    /// <summary>
    /// One option of a question of a job's form or a form template (the third result set of usp_JobForm_Manage 1 and usp_FormTemplate_Manage 4).
    /// </summary>
    public class FormOptionResult
    {
        /// <summary>
        /// Gets or sets the question the option belongs to (used to group the options; not sent).
        /// </summary>
        [JsonIgnore]
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the option id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the option text.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether choosing this option marks the applicant "Not qualified" (shown to the poster only).
        /// </summary>
        public bool IsScreenOut { get; set; }
    }

    /// <summary>
    /// One question of a job's form or a form template, in order, with its options.
    /// </summary>
    public class FormQuestionResult
    {
        /// <summary>
        /// Gets or sets the question id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the kind (QuestionKind 1 to 9).
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the question text.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the help text, or null.
        /// </summary>
        public string? HelpText { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the seeker must answer the question.
        /// </summary>
        public bool IsRequired { get; set; }

        /// <summary>
        /// Gets or sets the options, in order (empty for a kind without options).
        /// </summary>
        public List<FormOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// The questions shared by the job's form and a form template.
    /// </summary>
    public class FormQuestionsResult
    {
        /// <summary>
        /// Gets or sets the questions, in order.
        /// </summary>
        public List<FormQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// The application form of a job (JobPortal.usp_JobForm_Manage ActionId 1, PHASE.md JP1b section 3: { jobId, isLocked, questions }).
    /// </summary>
    public class JobFormResult: FormQuestionsResult
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the form is locked (an application arrived): existing questions stay as they are, new ones are optional.
        /// </summary>
        public bool IsLocked { get; set; }
    }
}
