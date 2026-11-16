namespace CatholicConnect.Parish.Infrastructure.Interfaces.Newsletter
{
    /// <summary>
    /// Data access of the newsletters (Parish.usp_Newsletter_Manage) for the signed-in user's parish.
    /// </summary>
    public interface INewsletterRepository
    {
        #region GET Methods

        /// <summary>Reads one page of the newsletters of the parish.</summary>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<NewsletterResult>> GetListAsync(NewsletterQueryDTO query);

        /// <summary>Reads one newsletter of the parish.</summary>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The newsletter, or null.</returns>
        Task<NewsletterResult?> GetByIdAsync(int id);

        /// <summary>Reads the file names and the content type of one newsletter of the parish.</summary>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The file, or null.</returns>
        Task<NewsletterFileResult?> GetFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a newsletter with its stored file.</summary>
        /// <param name="input">The form.</param>
        /// <param name="file">The stored file.</param>
        /// <returns>The outcome.</returns>
        Task<NewsletterSaveResult> AddAsync(NewsletterDTO input, NewsletterFileDTO file);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a newsletter, and replaces its file when a new one was stored.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="file">The new stored file, or null to keep the current one.</param>
        /// <returns>The outcome and the replaced file.</returns>
        Task<NewsletterSaveResult> UpdateAsync(NewsletterUpdateDTO input, NewsletterFileDTO? file);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes (soft delete) a newsletter; its file is kept with the row.</summary>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The outcome.</returns>
        Task<NewsletterSaveResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
