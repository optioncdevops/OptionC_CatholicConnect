namespace CatholicConnect.Parish.Infrastructure.Models.Output.StaffNote
{
    /// <summary>
    /// One note of a staff member (Parish.usp_StaffNote_Manage ActionId 4 and 5).
    /// </summary>
    public class StaffNoteResult
    {
        /// <summary>Gets or sets the note identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the staff member.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the date of the note.</summary>
        public DateTime NoteDate { get; set; }

        /// <summary>Gets or sets the title, or null.</summary>
        public string? Title { get; set; }

        /// <summary>Gets or sets the text.</summary>
        public string Notes { get; set; } = string.Empty;

        /// <summary>Gets or sets when the note was written (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_StaffNote_Manage.
    /// </summary>
    public class StaffNoteSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a StaffNoteStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_StaffNote_Manage (an add returns the new id when positive).
    /// </summary>
    public enum StaffNoteStatus
    {
        /// <summary>The same note exists on the same date.</summary>
        Duplicate = -99,

        /// <summary>The staff member is not one of the parish.</summary>
        StaffInvalid = -1,

        /// <summary>The note does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
