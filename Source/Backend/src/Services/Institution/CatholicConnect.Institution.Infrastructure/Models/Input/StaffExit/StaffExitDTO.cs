namespace CatholicConnect.Institution.Infrastructure.Models.Input.StaffExit
{
    /// <summary>
    /// The fields of an exit that can be changed (Institution.StaffExit, script 839): the reason, whether the person may be hired again and a note. Shared by the add and the update.
    /// </summary>
    public class StaffExitFieldsDTO
    {
        /// <summary>Gets or sets the exit reason (Institution.ExitReason.Id).</summary>
        public int ExitReasonId { get; set; }

        /// <summary>Gets or sets whether the person may be hired again.</summary>
        public bool EligibleToRehire { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The body of StaffExitController.SaveStaffExit: the staff row of the person, the date the person left and the fields. Saving ends every current staff row of the person
    /// and switches the login off. Checked by StaffExitDTOValidator.
    /// </summary>
    public class StaffExitDTO: StaffExitFieldsDTO
    {
        /// <summary>Gets or sets any live staff row (dbo.InstitutionStaff.Id) of the person in the token's institution.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the date the person left; not in the future (UTC date).</summary>
        public DateTime? ExitOn { get; set; }
    }

    /// <summary>
    /// The body of StaffExitController.UpdateStaffExit: the exit and the fields (the date is kept). Checked by StaffExitUpdateDTOValidator.
    /// </summary>
    public class StaffExitUpdateDTO: StaffExitFieldsDTO
    {
        /// <summary>Gets or sets the exit (Institution.StaffExit.Id) of the token's institution.</summary>
        public int Id { get; set; }
    }
}
