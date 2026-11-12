namespace CatholicConnect.Parish.Infrastructure.Interfaces.MemberNote
{
    /// <summary>
    /// Data access of the notes of a member of the signed-in user's parish.
    /// </summary>
    public interface IMemberNoteRepository
    {
        /// <summary>
        /// Reads the notes of a member of the parish, latest first.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The notes.</returns>
        Task<List<MemberNoteResult>> GetNotesAsync(int memberId);

        /// <summary>
        /// Reads one note of a member of the parish.
        /// </summary>
        /// <param name="id">The note identifier.</param>
        /// <returns>The note, or null.</returns>
        Task<MemberNoteResult?> GetNoteByIdAsync(int id);

        /// <summary>
        /// Adds a note on a member of the parish.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<MemberNoteSaveResult> AddNoteAsync(MemberNoteDTO input);

        /// <summary>
        /// Updates a note of a member of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<MemberNoteSaveResult> UpdateNoteAsync(MemberNoteUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a note of a member of the parish.
        /// </summary>
        /// <param name="id">The note identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<MemberNoteSaveResult> DeleteNoteAsync(int id);
    }
}
