namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.FormTemplate
{
    /// <summary>
    /// Data access of the form templates of the poster's unit: JobPortal.usp_FormTemplate_Manage (script 694). Every call is scoped by the procedure to the unit of
    /// the signed-in account (UserContextData.UserId through JobPortal.fn_PosterUnit); a template of another unit is not found.
    /// </summary>
    public interface IFormTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the form templates with the question counts and the total count (ActionId 5).
        /// </summary>
        /// <param name="query">The paging, name search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<FormTemplateListResult>> GetFormTemplatesAsync(FormTemplateQueryDTO query);

        /// <summary>
        /// Reads one form template of the poster's unit with its questions and options (ActionId 4).
        /// </summary>
        /// <param name="id">The template id.</param>
        /// <returns>The template, or null when it is not a live template of the poster's unit.</returns>
        Task<FormTemplateResult?> GetFormTemplateAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a template with its questions (ActionId 1).
        /// </summary>
        /// <param name="input">The name, modes and questions.</param>
        /// <returns>The outcome: the new id, or a negative JobManageStatus.</returns>
        Task<JobManageResult> SaveFormTemplateAsync(FormTemplateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a template and replaces its questions (ActionId 2).
        /// </summary>
        /// <param name="input">The template id, name, modes and questions.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> UpdateFormTemplateAsync(FormTemplateUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template (soft, ActionId 3).
        /// </summary>
        /// <param name="id">The template id.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        Task<JobManageResult> DeleteFormTemplateAsync(int id);

        #endregion DELETE Methods
    }
}
