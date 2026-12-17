namespace CatholicConnect.Diocese.Infrastructure.Models.Output.LegacyDiocese
{
    /// <summary>
    /// One school group of the diocese as the legacy SchoolGroup/GetSchoolGroupListPage lists it (for the duplicate name check of a save).
    /// </summary>
    public class LegacySchoolGroupResult
    {
        /// <summary>Gets or sets the group id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
