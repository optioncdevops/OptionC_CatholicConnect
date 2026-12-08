namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.FormTemplate
{
    /// <summary>
    /// One row of the form template list (JobPortal.usp_FormTemplate_Manage ActionId 5).
    /// </summary>
    public class FormTemplateListResult
    {
        /// <summary>
        /// Gets or sets the template id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the template name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of questions.
        /// </summary>
        public int QuestionCount { get; set; }

        /// <summary>
        /// Gets or sets when the template was last changed (UTC; the creation moment when it was never changed).
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// One form template with its questions (JobPortal.usp_FormTemplate_Manage ActionId 4, PHASE.md JP1b section 3: { id, name, resumeMode, coverLetterMode,
    /// questions }).
    /// </summary>
    public class FormTemplateResult: FormQuestionsResult
    {
        /// <summary>
        /// Gets or sets the template id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the template name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the résumé mode: 1 Required, 2 Optional, 3 Hidden.
        /// </summary>
        public int ResumeMode { get; set; }

        /// <summary>
        /// Gets or sets the cover letter mode: 1 Required, 2 Optional, 3 Hidden.
        /// </summary>
        public int CoverLetterMode { get; set; }
    }
}
