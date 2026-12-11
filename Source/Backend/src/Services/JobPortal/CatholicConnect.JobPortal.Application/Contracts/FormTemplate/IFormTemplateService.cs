namespace CatholicConnect.JobPortal.Application.Contracts.FormTemplate
{
    /// <summary>
    /// Business contract of the application form templates of the poster's unit (phase JP1b): the list, one template, save, update and delete. Every outcome
    /// carries an explicit status code and a catalog message (rule 0.27).
    /// </summary>
    public interface IFormTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the form templates of the poster's unit.
        /// </summary>
        /// <param name="query">The paging, name search and sort.</param>
        /// <returns>ResultArgs with a PagedResult of FormTemplateListResult.</returns>
        Task<ResultArgs> GetFormTemplatesAsync(FormTemplateQueryDTO query);

        /// <summary>
        /// Returns one form template of the poster's unit with its questions.
        /// </summary>
        /// <param name="id">The template id.</param>
        /// <returns>ResultArgs with the FormTemplateResult, or NotFound.</returns>
        Task<ResultArgs> GetFormTemplateAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new template.
        /// </summary>
        /// <param name="input">The name, modes and questions.</param>
        /// <returns>ResultArgs with the new template id (Created), or the refusal.</returns>
        Task<ResultArgs> SaveFormTemplateAsync(FormTemplateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a template and replaces its questions.
        /// </summary>
        /// <param name="input">The template id, name, modes and questions.</param>
        /// <returns>ResultArgs with the template id (Success), or the refusal.</returns>
        Task<ResultArgs> UpdateFormTemplateAsync(FormTemplateUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template of the poster's unit.
        /// </summary>
        /// <param name="id">The template id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> DeleteFormTemplateAsync(int id);

        #endregion DELETE Methods
    }
}
