namespace CatholicConnect.Donor.Infrastructure.Models.Output.GroupReport
{
    /// <summary>
    /// One group of the Donor Groups picker (Donor.usp_GroupReport_Manage ActionId 1).
    /// </summary>
    public class GroupReportPickerResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is a family group (else a friends group).</summary>
        public bool IsFamilyGroup { get; set; }
    }

    /// <summary>
    /// One row of the Donor Groups report (ActionId 2).
    /// </summary>
    public class GroupReportRowResult: GroupReportPickerResult
    {
        /// <summary>Gets or sets the purpose ("" when none).</summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>Gets or sets the joined, not exited, not deleted members.</summary>
        public int ActiveCount { get; set; }

        /// <summary>Gets or sets the members of any other status, not deleted.</summary>
        public int InactiveCount { get; set; }
    }
}
