namespace CatholicConnect.Parish.Application.Contracts.MemberNote
{
    /// <summary>
    /// Business operations of the notes of a member of the signed-in user's parish.
    /// </summary>
    public interface IMemberNoteService
    {
        /// <summary>
        /// Returns the notes of a member of the parish, latest first.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the notes.</returns>
        Task<ResultArgs> GetNotesAsync(int memberId);

        /// <summary>
        /// Returns one note of a member of the parish.
        /// </summary>
        /// <param name="id">The note identifier.</param>
        /// <returns>ResultArgs containing the note.</returns>
        Task<ResultArgs> GetNoteByIdAsync(int id);

        /// <summary>
        /// Adds a note on a member of the parish.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddNoteAsync(MemberNoteDTO input);

        /// <summary>
        /// Updates a note of a member of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateNoteAsync(MemberNoteUpdateDTO input);

        /// <summary>
        /// Deletes a note of a member of the parish.
        /// </summary>
        /// <param name="id">The note identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteNoteAsync(int id);
    }
}
