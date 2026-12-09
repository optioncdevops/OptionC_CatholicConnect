namespace CatholicConnect.Institution.Infrastructure.Models.Output.StaffExit
{
    /// <summary>
    /// The Exit tab of a person (Institution.usp_StaffExit_Manage ActionId 3): the newest exit (Id null when none yet) and the person's current state here.
    /// </summary>
    public class StaffExitResult
    {
        /// <summary>Gets or sets the exit identifier, or null when the person has no exit yet.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the staff row the exit was recorded on, or null.</summary>
        public int? StaffId { get; set; }

        /// <summary>Gets or sets the date the person left, or null.</summary>
        public DateTime? ExitOn { get; set; }

        /// <summary>Gets or sets the exit reason, or null.</summary>
        public int? ExitReasonId { get; set; }

        /// <summary>Gets or sets the name of the exit reason, or null.</summary>
        public string? ExitReasonName { get; set; }

        /// <summary>Gets or sets whether the person may be hired again, or null.</summary>
        public bool? EligibleToRehire { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets whether the person has a current staff row here (an exit can be recorded).</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Gets or sets whether a current row was added by a congregation assignment (the congregation ends it, not this tab).</summary>
        public bool IsCongregationAssigned { get; set; }

        /// <summary>Gets or sets whether a current row is marked Admin or has a login (only the Admin records the exit), or, for a person who has left, a row the newest exit ended was (only the Admin edits the exit).</summary>
        public bool AdminOnly { get; set; }
    }
}
