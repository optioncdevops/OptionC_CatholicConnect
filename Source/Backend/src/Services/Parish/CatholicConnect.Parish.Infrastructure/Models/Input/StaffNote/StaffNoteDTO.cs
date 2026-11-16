namespace CatholicConnect.Parish.Infrastructure.Models.Input.StaffNote
{
    /// <summary>
    /// Input DTO to add a note on a staff member: the staff member, the date, the optional title and the text. Bound from the JSON body of StaffNoteController.SaveNote.
    /// </summary>
    public class StaffNoteDTO
    {
        /// <summary>
        /// Gets or sets the staff member the note belongs to (Parish.Staff.UserId of the parish).
        /// </summary>
        public int StaffId { get; set; }

        /// <summary>
        /// Gets or sets the date of the note (required).
        /// </summary>
        public DateTime? NoteDate { get; set; }

        /// <summary>
        /// Gets or sets the title, or null.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the text (required).
        /// </summary>
        public string Notes { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to update a note: the same fields plus the identifier (the staff member never changes). Bound from the JSON body of StaffNoteController.UpdateNote.
    /// </summary>
    public class StaffNoteUpdateDTO: StaffNoteDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the note to update.
        /// </summary>
        public int Id { get; set; }
    }
}
