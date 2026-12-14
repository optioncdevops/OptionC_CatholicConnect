namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff resources of the Parish microservice (Prayer Content).
    /// </summary>
    public interface ICatholicResourceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own resources.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CatholicResourceListResult>> GetCatholicResourcesAsync(CatholicResourceQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the resources of the caller's parish.
        /// </summary>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ContentSaveResult> SaveCatholicResourceAsync(CatholicResourceDTO input);

        /// <summary>
        /// Records a stored file on one of the resources of the caller's parish, replacing the file it named before.
        /// </summary>
        /// <param name="input">The resource, the original and the stored file name.</param>
        /// <returns>The id in Result (0 when the row is not the parish's) and the stored name the row named before.</returns>
        Task<CatholicResourceFileResult> SetCatholicResourceFileAsync(CatholicResourceFileSaveDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the resources of the caller's parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>1 in Result when deleted, 0 when not found.</returns>
        Task<ContentSaveResult> DeleteCatholicResourceAsync(int id);

        /// <summary>
        /// Clears the file of one of the resources of the caller's parish.
        /// </summary>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The id in Result (0 when the row is not the parish's) and the stored name the row named before.</returns>
        Task<CatholicResourceFileResult> ClearCatholicResourceFileAsync(int id);

        #endregion DELETE Methods
    }
}
