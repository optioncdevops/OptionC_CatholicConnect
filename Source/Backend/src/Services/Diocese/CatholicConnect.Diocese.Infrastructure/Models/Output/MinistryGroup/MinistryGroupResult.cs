namespace CatholicConnect.Diocese.Infrastructure.Models.Output.MinistryGroup
{
    /// <summary>
    /// The columns every read of a group returns (Diocese.usp_MinistryGroup_Manage ActionIds 1 and 2).
    /// </summary>
    public class MinistryGroupBaseResult
    {
        /// <summary>
        /// Gets or sets the group (ministry) identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the kind of body: 1 association, 2 council, 3 commission, 4 community.
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the body is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the signed-in user may edit the body (an active Director, President or Vice President of an active body).
        /// </summary>
        public bool CanEdit { get; set; }
    }

    /// <summary>
    /// A group as "my groups" shows it (Diocese.usp_MinistryGroup_Manage ActionId 1): the base columns and the counts.
    /// </summary>
    public class MinistryGroupSummaryResult: MinistryGroupBaseResult
    {
        /// <summary>
        /// Gets or sets the number of active members.
        /// </summary>
        public int ActiveMemberCount { get; set; }

        /// <summary>
        /// Gets or sets the number of live activities.
        /// </summary>
        public int ActivityCount { get; set; }
    }

    /// <summary>
    /// The header of one group (Diocese.usp_MinistryGroup_Manage ActionId 2): the base columns, the vision and the mission. A type of its own, so the list and the header never share one.
    /// </summary>
    public class MinistryGroupResult: MinistryGroupBaseResult
    {
        /// <summary>
        /// Gets or sets the vision, or null.
        /// </summary>
        public string? Vision { get; set; }

        /// <summary>
        /// Gets or sets the mission, or null.
        /// </summary>
        public string? Mission { get; set; }
    }

    /// <summary>
    /// A member of a group as the details page lists it (Diocese.usp_MinistryGroup_Manage ActionId 3).
    /// </summary>
    public class MinistryGroupMemberResult
    {
        /// <summary>
        /// Gets or sets the member row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the office-bearer role.
        /// </summary>
        public string ManagementRoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date of joining.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the date of exit, or null.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Active, 2 Inactive, 3 Exit.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// A meeting as the details page lists it (Diocese.usp_MinistryGroup_Manage ActionId 5).
    /// </summary>
    public class MinistryGroupMeetingResult
    {
        /// <summary>
        /// Gets or sets the meeting identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the meeting name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start of the meeting.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the end of the meeting.
        /// </summary>
        public DateTime EndsAt { get; set; }
    }
}
