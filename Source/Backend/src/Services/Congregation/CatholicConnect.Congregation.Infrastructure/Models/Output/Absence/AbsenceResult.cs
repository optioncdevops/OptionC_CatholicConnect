namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Absence
{
    /// <summary>
    /// A row of Absence/GetAbsences and the answer of GetAbsence (Congregation.usp_Absence_Manage ActionIds 5, 6): the Diocese absence row plus the diocese.
    /// </summary>
    public class AbsenceResult: CongregationAbsenceListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }
}
