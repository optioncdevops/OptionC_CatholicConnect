namespace CatholicConnect.DPCommon.Application.Contracts.ReligiousPerson
{
    /// <summary>
    /// Business operations of the religious women, religious men and seminarians shared by the Diocese and Parish portals. Every method takes the type of the
    /// calling page (8, 9 or 35); the scope is the signed-in user's diocese, narrowed to the signed-in user's parish for a Parish portal user.
    /// </summary>
    public interface IReligiousPersonService
    {
        /// <summary>
        /// Returns one page of the live people of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(int personType, ReligiousPersonQueryDTO query);

        /// <summary>
        /// Returns one person of the type in the scope with the sacraments and the two grids.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the person.</returns>
        Task<ResultArgs> GetByIdAsync(int personType, int id);

        /// <summary>
        /// Returns the lists of the form for the type.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync(int personType);

        /// <summary>
        /// Returns the photo of a person of the type in the scope as an image file.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int personType, int id);

        /// <summary>
        /// Adds a person of the type.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(int personType, ReligiousPersonDTO input);

        /// <summary>
        /// Updates a person of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(int personType, ReligiousPersonUpdateDTO input);

        /// <summary>
        /// Stores the photo of a person of the type in the scope, replacing the previous one.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The person and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotoAsync(int personType, ReligiousPersonPhotoDTO input);

        /// <summary>
        /// Removes the photo of a person of the type in the scope.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemovePhotoAsync(int personType, int id);

        /// <summary>
        /// Deletes a person of the type in the scope with the sign-in account and the photo.
        /// </summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int personType, int id);
    }
}
