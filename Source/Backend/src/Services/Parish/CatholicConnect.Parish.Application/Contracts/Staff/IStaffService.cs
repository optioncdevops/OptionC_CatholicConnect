namespace CatholicConnect.Parish.Application.Contracts.Staff
{
    /// <summary>
    /// Business operations of the Staff screens and of the staff part of Archive Users for the signed-in user's parish.
    /// </summary>
    public interface IStaffService
    {
        /// <summary>
        /// Returns one page of the live, not archived staff of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query);

        /// <summary>
        /// Returns one page of the archived staff of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetArchivedListAsync(StaffQueryDTO query);

        /// <summary>
        /// Returns one staff member of the parish with the roles held.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs containing the staff member.</returns>
        Task<ResultArgs> GetStaffByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the staff form.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the photo of a staff member of the parish as an image file.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int id);

        /// <summary>
        /// Adds a staff member of the parish with the sign-in account, the roles, the contact details and the photo.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddStaffAsync(StaffDTO input);

        /// <summary>
        /// Updates a staff member of the parish, with a new or removed photo.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input);

        /// <summary>
        /// Archives a staff member of the parish.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ArchiveStaffAsync(int id);

        /// <summary>
        /// Restores an archived staff member of the parish.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RestoreStaffAsync(int id);

        /// <summary>
        /// Deletes a staff member of the parish.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteStaffAsync(int id);
    }
}
