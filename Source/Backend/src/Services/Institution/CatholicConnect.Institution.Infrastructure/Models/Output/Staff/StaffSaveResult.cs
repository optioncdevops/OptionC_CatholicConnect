namespace CatholicConnect.Institution.Infrastructure.Models.Output.Staff
{
    /// <summary>
    /// The answer of the Add and Edit writes of Institution.usp_Staff_Manage (ActionIds 1 and 2, script 925): the result and, for a Head role held by someone else, the holder's name.
    /// </summary>
    public class StaffSaveResult
    {
        /// <summary>Gets or sets the result: the staff id when positive, otherwise a StaffOutcome.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the name of the person who holds the Head role now (StaffOutcome.HeadRoleTaken), or null.</summary>
        public string? HolderName { get; set; }
    }
}
