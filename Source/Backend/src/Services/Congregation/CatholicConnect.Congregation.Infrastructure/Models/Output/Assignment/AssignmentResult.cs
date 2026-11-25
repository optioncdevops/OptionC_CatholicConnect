namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Assignment
{
    /// <summary>
    /// A row of Assignment/GetAssignments and the answer of GetAssignment (Congregation.usp_Assignment_Manage ActionIds 5, 6): the Diocese assignment row plus the
    /// diocese and the approval of decision RC19.
    /// </summary>
    public class AssignmentResult: CongregationAssignmentListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }
}
