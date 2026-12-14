namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff resources of the Parish microservice (Prayer Content, feature 132).
    /// </summary>
    public interface ICatholicResourceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own resources.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of CatholicResourceListResult.</returns>
        Task<ResultArgs> GetCatholicResourcesAsync(CatholicResourceQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the resources.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with 201 (added), 200 (changed), 404 or 409.</returns>
        Task<ResultArgs> SaveCatholicResourceAsync(CatholicResourceDTO input);

        /// <summary>
        /// Stores a PDF, PNG or JPEG file on one of the resources, replacing the file it had.
        /// </summary>
        /// <param name="input">The resource and the file.</param>
        /// <returns>A ResultArgs with 200, 404 or 422.</returns>
        Task<ResultArgs> UploadCatholicResourceFileAsync(CatholicResourceFileDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the resources.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteCatholicResourceAsync(int id);

        /// <summary>
        /// Removes the file of one of the resources (the row first, then the file).
        /// </summary>
        /// <param name="id">The resource identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteCatholicResourceFileAsync(int id);

        #endregion DELETE Methods
    }
}
