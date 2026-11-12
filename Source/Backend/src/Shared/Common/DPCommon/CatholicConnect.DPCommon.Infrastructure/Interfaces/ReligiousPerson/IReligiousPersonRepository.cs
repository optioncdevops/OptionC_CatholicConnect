namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.ReligiousPerson
{
    /// <summary>
    /// Data access of the religious women, religious men and seminarians shared by the Diocese and Parish portals (dbo.usp_ReligiousPerson_Manage). The scope is the
    /// signed-in user's diocese, narrowed to the signed-in user's parish for a Parish portal user.
    /// </summary>
    public interface IReligiousPersonRepository
    {
        /// <summary>
        /// Reads one page of the live people of the type in the scope.
        /// </summary>
        /// <param name="personType">The type (8, 9 or 35).</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ReligiousPersonBaseResult>> GetListAsync(int personType, ReligiousPersonQueryDTO query);

        /// <summary>
        /// Reads one person of the type in the scope with the sacraments and the two grids.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The person, or null.</returns>
        Task<ReligiousPersonDetailResult?> GetByIdAsync(int personType, int id);

        /// <summary>
        /// Reads the lists of the form for the type.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <returns>The lists.</returns>
        Task<ReligiousPersonOptionsResult> GetOptionsAsync(int personType);

        /// <summary>
        /// Reads the stored photo file name of a person of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The file name, or null.</returns>
        Task<string?> GetPhotoFileNameAsync(int personType, int id);

        /// <summary>
        /// Adds a person of the type with the sacraments, the grids and the sign-in account when access is given.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<ReligiousPersonSaveResult> AddAsync(int personType, ReligiousPersonDTO input);

        /// <summary>
        /// Updates a person of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<ReligiousPersonSaveResult> UpdateAsync(int personType, ReligiousPersonUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a person of the type in the scope with the sign-in account.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome with the photo file to remove.</returns>
        Task<ReligiousPersonSaveResult> DeleteAsync(int personType, int id);

        /// <summary>
        /// Sets the photo of a person of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <param name="photoFileName">The stored file name.</param>
        /// <returns>The outcome with the replaced file to remove.</returns>
        Task<ReligiousPersonSaveResult> SetPhotoAsync(int personType, int id, string photoFileName);

        /// <summary>
        /// Removes the photo of a person of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome with the removed file.</returns>
        Task<ReligiousPersonSaveResult> RemovePhotoAsync(int personType, int id);
    }
}
