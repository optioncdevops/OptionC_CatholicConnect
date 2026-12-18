namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The JSON body of the legacy SchoolGroup/UpdateSchoolGroup: the save body plus the id of the group being changed (0 in an insert body,
    /// where the legacy API ignores it).
    /// </summary>
    public class LegacySchoolGroupUpdateDTO: LegacySchoolGroupSaveDTO
    {
        /// <summary>Gets or sets the id of the group (Diocese.SchoolGroups.SchoolGroupID).</summary>
        public int SchoolGroupId { get; set; }
    }
}
