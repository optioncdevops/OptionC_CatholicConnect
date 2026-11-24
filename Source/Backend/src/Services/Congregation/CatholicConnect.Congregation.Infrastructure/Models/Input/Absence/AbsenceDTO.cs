namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Absence
{
    /// <summary>
    /// The query of Absence/GetAbsences: the absences of one member or of the presences in scope, with the status filter.
    /// </summary>
    public class AbsenceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the member, or null for every member.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the status filter (1 Planned, 2 Away Now, 3 Overdue, 4 Returned), or null for all.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The query of Absence/GetAbsenceOptions: the optional presence whose diocese's country is the default of the dialog.
    /// </summary>
    public class AbsenceOptionQueryDTO
    {
        /// <summary>Gets or sets the presence, or null (then no diocese country).</summary>
        public int? PresenceId { get; set; }
    }
}
