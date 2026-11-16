namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the worship templates of the signed-in user's parish (menu "Worship Templates"; P50: a template is a flagged service).
    /// </summary>
    public interface IWorshipTemplateService
    {
        /// <summary>Returns one page of the templates.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetTemplatesAsync(WorshipTemplateQueryDTO query);

        /// <summary>Removes the template flag of a template (the service stays).</summary>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveTemplateAsync(int id);
    }
}
