namespace CatholicConnect.Parish.Infrastructure.Interfaces.StaffNote
{
    /// <summary>
    /// Data access of the notes of a staff member of the signed-in user's parish.
    /// </summary>
    public interface IStaffNoteRepository
    {
        /// <summary>
        /// Reads the notes of a staff member of the parish, latest first.
        /// </summary>
        /// <param name="staffId">The staff member identifier.</param>
        /// <returns>The notes.</returns>
        Task<List<StaffNoteResult>> GetNotesAsync(int staffId);

        /// <summary>
        /// Reads one note of a staff member of the parish.
        /// </summary>
        /// <param name="id">The note identifier.</param>
        /// <returns>The note, or null.</returns>
        Task<StaffNoteResult?> GetNoteByIdAsync(int id);

        /// <summary>
        /// Adds a note on a staff member of the parish.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<StaffNoteSaveResult> AddNoteAsync(StaffNoteDTO input);

        /// <summary>
        /// Updates a note of a staff member of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<StaffNoteSaveResult> UpdateNoteAsync(StaffNoteUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a note of a staff member of the parish.
        /// </summary>
        /// <param name="id">The note identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<StaffNoteSaveResult> DeleteNoteAsync(int id);
    }
}
