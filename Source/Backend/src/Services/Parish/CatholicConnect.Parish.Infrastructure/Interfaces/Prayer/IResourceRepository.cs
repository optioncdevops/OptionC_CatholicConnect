namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the Catholic resources of the Parish microservice (Parish.usp_Resource_Get and Parish.usp_Resource_GetFile). The parish is the token's.
    /// </summary>
    public interface IResourceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the resource links and the items of the parish.
        /// </summary>
        /// <returns>The links and the parish items.</returns>
        Task<ResourcesResult> GetResourcesAsync();

        /// <summary>
        /// Reads the stored file of one resource of the caller's parish.
        /// </summary>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The original and the stored file name, or null when the resource is not the parish's, is deleted or has no file.</returns>
        Task<ResourceFileResult?> GetResourceFileAsync(int id);

        #endregion GET Methods
    }
}
