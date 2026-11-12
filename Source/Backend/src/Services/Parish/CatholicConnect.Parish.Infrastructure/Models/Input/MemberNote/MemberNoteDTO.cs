namespace CatholicConnect.Parish.Infrastructure.Models.Input.MemberNote
{
    /// <summary>
    /// Input DTO to add a note on a member: the member, the date, the optional title and the text. Bound from the JSON body of MemberNoteController.SaveNote.
    /// </summary>
    public class MemberNoteDTO
    {
        /// <summary>
        /// Gets or sets the member the note belongs to (Parish.Member.Id of the parish).
        /// </summary>
        public int MemberId { get; set; }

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
    /// Input DTO to update a note: the same fields plus the identifier (the member never changes). Bound from the JSON body of MemberNoteController.UpdateNote.
    /// </summary>
    public class MemberNoteUpdateDTO: MemberNoteDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the note to update.
        /// </summary>
        public int Id { get; set; }
    }
}
