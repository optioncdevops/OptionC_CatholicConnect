namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.FormTemplate
{
    /// <summary>
    /// Input DTO of a new form template (FormTemplateController.SaveFormTemplate): the name, the résumé and cover-letter modes and the questions. The unit and the
    /// audit columns are the server's (the token's account), never values of the request. Question and option ids sent are ignored: a template's ids are its own.
    /// </summary>
    public class FormTemplateDTO: FormQuestionsDTO
    {
        /// <summary>
        /// Gets or sets the template name (1 to 100 characters, unique per unit among live templates).
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the résumé mode a job takes from the template: 1 Required, 2 Optional, 3 Hidden.
        /// </summary>
        public int ResumeMode { get; set; } = 1;

        /// <summary>
        /// Gets or sets the cover letter mode a job takes from the template: 1 Required, 2 Optional, 3 Hidden.
        /// </summary>
        public int CoverLetterMode { get; set; } = 2;
    }

    /// <summary>
    /// Input DTO of a form template change (FormTemplateController.UpdateFormTemplate): the template id and the fields of FormTemplateDTO; the questions replace
    /// the stored ones.
    /// </summary>
    public class FormTemplateUpdateDTO: FormTemplateDTO
    {
        /// <summary>
        /// Gets or sets the template id.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the form template list (FormTemplateController.GetFormTemplates): the shared paging, search (name prefix) and sort values (Name, UpdatedAt). The
    /// unit is the token account's.
    /// </summary>
    public class FormTemplateQueryDTO: PagedQueryDTO
    {
    }
}
