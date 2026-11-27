namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Ministry
{
    /// <summary>
    /// One member of a ministry body as sent with a save: the diocese account, the office-bearer role, the dates and the status. The property names are the JSON names that
    /// Diocese.usp_Ministry_Manage reads from its @Members array.
    /// </summary>
    public class MinistryMemberDTO
    {
        /// <summary>
        /// Gets or sets the identifier of an existing member row (kept with its history), or null for a new member.
        /// </summary>
        public int? Id { get; set; }

        /// <summary>
        /// Gets or sets the diocese account of the member (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the office-bearer role (dbo.ManagementRole.Id).
        /// </summary>
        public int ManagementRoleId { get; set; }

        /// <summary>
        /// Gets or sets the date of joining.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the date of exit, present exactly when the status is Exit.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Active, 2 Inactive, 3 Exit.
        /// </summary>
        public int Status { get; set; } = 1;
    }

    /// <summary>
    /// The columns every ministry save sends (add and update): the body and, optionally, its full member list. The kind is the controller's, the diocese and the audit columns are
    /// the signed-in user's: none of them is part of a body.
    /// </summary>
    public class MinistryBaseDTO
    {
        /// <summary>
        /// Gets or sets the name, unique per diocese and kind.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the body is active (the legacy status 1 Active / 2 Inactive).
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the vision.
        /// </summary>
        public string? Vision { get; set; }

        /// <summary>
        /// Gets or sets the mission.
        /// </summary>
        public string? Mission { get; set; }

        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the association accepts clergy as members (associations only; ignored by the other kinds).
        /// </summary>
        public bool AllowPriestNun { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the association accepts staff as members (associations only; ignored by the other kinds).
        /// </summary>
        public bool AllowStaff { get; set; } = true;

        /// <summary>
        /// Gets or sets the full member list: on an add the first members, on an update the new complete list (rows with an Id are kept, rows without one are added, the rest are
        /// removed). Null on an update leaves the members as they are.
        /// </summary>
        public List<MinistryMemberDTO>? Members { get; set; }
    }

    /// <summary>
    /// Input DTO to add a ministry body.
    /// </summary>
    public class MinistryDTO: MinistryBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a ministry body: the base columns plus the identifier.
    /// </summary>
    public class MinistryUpdateDTO: MinistryBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the body to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the ministry list: paging, search (prefix of the name) and sort (name, establishedOn, status).
    /// </summary>
    public class MinistryQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the "Ministries" page: the paging, search and sort of a ministry list and the kind to show, or null for every kind.
    /// </summary>
    public class MinistryOverviewQueryDTO: MinistryQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind of body to list (1 association, 2 council, 3 commission, 4 community), or null for every kind.
        /// </summary>
        public byte? Kind { get; set; }
    }

    /// <summary>
    /// Query of the people a member may be chosen from: a prefix of the first or last name and the number of rows wanted.
    /// </summary>
    public class MinistryPersonQueryDTO
    {
        /// <summary>
        /// Gets or sets the prefix of the first or last name, or null for the first rows by name.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Gets or sets the number of rows wanted (1 to the maximum, default 10).
        /// </summary>
        public int PageSize { get; set; } = 10;
    }
}
