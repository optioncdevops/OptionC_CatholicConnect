namespace CatholicConnect.Institution.Infrastructure.Models.Output.StaffRecognition
{
    /// <summary>
    /// A recognition of a person's list (Institution.usp_StaffRecognition_Manage ActionId 5).
    /// </summary>
    public class StaffRecognitionResult
    {
        /// <summary>Gets or sets the award identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets who gave the award, or null.</summary>
        public string? AwardedBy { get; set; }

        /// <summary>Gets or sets the date of the award.</summary>
        public DateTime AwardedOn { get; set; }

        /// <summary>Gets or sets the milestone the award confirms, or null.</summary>
        public byte? MilestoneYears { get; set; }
    }

    /// <summary>
    /// One recognition with its note (Institution.usp_StaffRecognition_Manage ActionId 4).
    /// </summary>
    public class StaffRecognitionDetailResult: StaffRecognitionResult
    {
        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The service record of a person (Institution.usp_StaffRecognition_Manage ActionId 6): years of service, the role history and the milestone suggestions.
    /// </summary>
    public class StaffServiceRecordResult
    {
        /// <summary>Gets or sets the days of service, the gaps excluded.</summary>
        public int ServiceDays { get; set; }

        /// <summary>Gets or sets the years of service (days / 365.25, one decimal, rounded down).</summary>
        public decimal YearsOfService { get; set; }

        /// <summary>Gets or sets the first day of the person's first staff row here, or null.</summary>
        public DateTime? FirstDateFrom { get; set; }

        /// <summary>Gets or sets a value indicating whether the person has a current staff row here.</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Gets or sets the role history, newest first.</summary>
        public List<StaffRoleHistoryResult> RoleHistory { get; set; } = [];

        /// <summary>Gets or sets the milestones reached and not yet awarded.</summary>
        public List<StaffMilestoneResult> Milestones { get; set; } = [];
    }

    /// <summary>
    /// One role of the person's role history (a staff row).
    /// </summary>
    public class StaffRoleHistoryResult
    {
        /// <summary>Gets or sets the staff row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the job role name.</summary>
        public string JobRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the job role category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day in the role.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day in the role, or null while current.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the row was added by a congregation assignment (read only, IN25).</summary>
        public bool IsCongregationAssigned { get; set; }
    }

    /// <summary>
    /// A milestone the person has reached and has no award for (decision T10).
    /// </summary>
    public class StaffMilestoneResult
    {
        /// <summary>Gets or sets the milestone (5, 10 or 25 years).</summary>
        public byte MilestoneYears { get; set; }

        /// <summary>Gets or sets the suggested title ("{N} Years Of Service").</summary>
        public string Title { get; set; } = string.Empty;
    }
}
