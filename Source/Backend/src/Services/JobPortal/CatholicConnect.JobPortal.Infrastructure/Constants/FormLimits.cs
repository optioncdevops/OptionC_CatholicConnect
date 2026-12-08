namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the application form and the form templates (script 694, PHASE.md JP1b section 2), shared by the validators and the parameter sizes of the
    /// repositories (rule 0.20). JobPortal.fn_FormQuestionsInvalid checks the same values again in SQL.
    /// </summary>
    public static class FormLimits
    {
        /// <summary>The most questions of one form.</summary>
        public const int QuestionsMax = 20;

        /// <summary>The fewest options of a single or multiple choice question.</summary>
        public const int OptionsMin = 2;

        /// <summary>The most options of a single or multiple choice question.</summary>
        public const int OptionsMax = 20;

        /// <summary>The number of options of a Yes / No question ("Yes" then "No").</summary>
        public const int YesNoOptionCount = 2;

        /// <summary>The longest question text (JobPortal.JobQuestion.Text).</summary>
        public const int QuestionTextMaxLength = 300;

        /// <summary>The longest help text of a question (JobPortal.JobQuestion.HelpText).</summary>
        public const int HelpTextMaxLength = 500;

        /// <summary>The longest option text (JobPortal.JobQuestionOption.Text).</summary>
        public const int OptionTextMaxLength = 150;

        /// <summary>The longest template name (JobPortal.FormTemplate.Name).</summary>
        public const int TemplateNameMaxLength = 100;

        /// <summary>
        /// The largest request body of SaveJobForm, SaveFormTemplate and UpdateFormTemplate, in bytes (512 KB, [RequestSizeLimit]). The largest valid form holds
        /// about 76,000 characters of text (20 questions of 300 + 500, 20 x 20 options of 150); at up to 3 bytes a character in UTF-8, with the JSON names, it
        /// stays under 300 KB, so a valid form always fits and an oversized body is refused before it is read.
        /// </summary>
        public const int RequestMaxBytes = 524_288;

        /// <summary>The sort column names the template list accepts (the procedure's whitelist; anything else sorts by the name).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["Name", "UpdatedAt"];
    }
}
