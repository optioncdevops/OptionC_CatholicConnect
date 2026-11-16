namespace CatholicConnect.Parish.Infrastructure.Interfaces.Staff
{
    /// <summary>
    /// Data access of the staff of the signed-in user's parish (Parish.usp_Staff_Manage).
    /// </summary>
    public interface IStaffRepository
    {
        /// <summary>
        /// Reads one page of the live, not archived staff of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StaffBaseResult>> GetStaffListAsync(StaffQueryDTO query);

        /// <summary>
        /// Reads one page of the archived staff of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ArchivedStaffResult>> GetArchivedListAsync(StaffQueryDTO query);

        /// <summary>
        /// Reads one staff member of the parish with the roles held.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The staff member and the roles, or null.</returns>
        Task<StaffDetailResult?> GetStaffByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the staff form.
        /// </summary>
        /// <returns>The lists and the setting.</returns>
        Task<StaffOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored photo file name of a staff member of the parish.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The file name, or null.</returns>
        Task<string?> GetPhotoFileNameAsync(int id);

        /// <summary>
        /// Adds a staff member with the sign-in account, the roles and the contact details.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The name the service stored the photo under, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<StaffSaveResult> AddStaffAsync(StaffDTO input, string? photoFileName);

        /// <summary>
        /// Updates a staff member.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="photoFileName">The name the service stored a new photo under, or null.</param>
        /// <returns>The outcome of the update.</returns>
        Task<StaffSaveResult> UpdateStaffAsync(StaffUpdateDTO input, string? photoFileName);

        /// <summary>
        /// Archives a staff member.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome of the archive.</returns>
        Task<StaffSaveResult> ArchiveStaffAsync(int id);

        /// <summary>
        /// Restores an archived staff member.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome of the restore.</returns>
        Task<StaffSaveResult> RestoreStaffAsync(int id);

        /// <summary>
        /// Deletes (soft delete) a staff member.
        /// </summary>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<StaffSaveResult> DeleteStaffAsync(int id);
    }
}
