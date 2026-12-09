namespace CatholicConnect.Institution.Infrastructure.Models.Output.JobRole
{
    /// <summary>
    /// An active job role of the token's institution for the staff form (Institution.usp_JobRole_Manage ActionId 6, JobRoleController.GetJobRoleOptions; IN32).
    /// </summary>
    public class JobRoleOptionResult
    {
        /// <summary>Gets or sets the role identifier (Institution.JobRole.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category (dbo.InstitutionRoleCategory.Id).</summary>
        public int RoleCategoryId { get; set; }

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the fixed code of a seeded role (survives a rename), or null for a role the institution added.</summary>
        public string? SystemCode { get; set; }
    }

    /// <summary>
    /// A job role of the Job Roles list and the edit dialog (Institution.usp_JobRole_Manage ActionIds 4 and 5).
    /// </summary>
    public class JobRoleResult: JobRoleOptionResult
    {
        /// <summary>Gets or sets the place of the role in the lists.</summary>
        public int DisplayOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff form offers the role.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of current staff rows that hold the role (a role held is never deleted, only deactivated).</summary>
        public int CurrentStaffCount { get; set; }
    }

    /// <summary>
    /// An active job role category of the Category select (Institution.usp_JobRole_Manage ActionId 7).
    /// </summary>
    public class JobRoleCategoryResult
    {
        /// <summary>Gets or sets the category identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
