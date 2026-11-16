namespace CatholicConnect.Parish.Application.Contracts.Newsletter
{
    /// <summary>
    /// Business operations of the newsletters of the parish (decision P57): the list, one newsletter, its file, and the add, update and delete with the
    /// file stored under the service file root.
    /// </summary>
    public interface INewsletterService
    {
        #region GET Methods

        /// <summary>Returns one page of the newsletters of the parish.</summary>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetNewslettersAsync(NewsletterQueryDTO query);

        /// <summary>Returns one newsletter of the parish.</summary>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>ResultArgs containing the newsletter.</returns>
        Task<ResultArgs> GetNewsletterAsync(int id);

        /// <summary>Returns the file of one newsletter of the parish.</summary>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetNewsletterFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Stores the uploaded file and adds a newsletter with it.</summary>
        /// <param name="input">The form with the file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddNewsletterAsync(NewsletterDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a newsletter, and replaces its file when a new one is uploaded.</summary>
        /// <param name="input">The form with the identifier and the optional file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateNewsletterAsync(NewsletterUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a newsletter; its file is kept with the row.</summary>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteNewsletterAsync(int id);

        #endregion DELETE Methods
    }
}
