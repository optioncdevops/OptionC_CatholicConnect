namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The JSON body of the legacy SchoolGroup/InsertSchoolGroup (SaveSchoolGroupRequest), read by the Diocese API to check it before the call is
    /// forwarded unchanged (Doc/Migration/OptionCDioceseApi/Inventory/D_directory_groups_dashboard.md section 4). The ids travel as text.
    /// </summary>
    public class LegacySchoolGroupSaveDTO
    {
        /// <summary>Gets or sets the group name.</summary>
        public string? Name { get; set; }

        /// <summary>Gets or sets the organization ids of the group's schools.</summary>
        public List<string?>? Schools { get; set; }

        /// <summary>Gets or sets the site login ids of the group's members.</summary>
        public List<string?>? Members { get; set; }
    }
}
