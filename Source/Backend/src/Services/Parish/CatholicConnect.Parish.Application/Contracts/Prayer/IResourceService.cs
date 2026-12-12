namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the Catholic resources of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface IResourceService
    {
        #region GET Methods

        /// <summary>
        /// Returns the resource links and the items of the parish.
        /// </summary>
        /// <returns>A ResultArgs holding a ResourcesResult.</returns>
        Task<ResultArgs> GetResourcesAsync();

        /// <summary>
        /// Returns the uploaded file of one resource of the parish, to be shown inline.
        /// </summary>
        /// <param name="id">The resource identifier.</param>
        /// <returns>A ResultArgs holding a FileDownloadResult, or 404.</returns>
        Task<ResultArgs> GetResourceFileAsync(int id);

        #endregion GET Methods
    }
}
