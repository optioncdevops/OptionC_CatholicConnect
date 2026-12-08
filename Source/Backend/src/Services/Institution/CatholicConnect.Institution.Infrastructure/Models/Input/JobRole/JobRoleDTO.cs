namespace CatholicConnect.Institution.Infrastructure.Models.Input.JobRole
{
    /// <summary>
    /// The fields of a job role the Job Roles page edits (decision IN32): name, category, display order, active. The system code of a seeded role is never an input. The body of
    /// JobRoleController.SaveJobRole; checked by JobRoleBaseDTOValidator.
    /// </summary>
    public class JobRoleBaseDTO
    {
        /// <summary>Gets or sets the name, unique among the institution's live roles.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category (dbo.InstitutionRoleCategory.Id).</summary>
        public int RoleCategoryId { get; set; }

        /// <summary>Gets or sets the place of the role in the lists (lower first).</summary>
        public int DisplayOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff form offers the role.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// The body of JobRoleController.UpdateJobRole: the role to change and its fields. Checked by JobRoleDTOValidator.
    /// </summary>
    public class JobRoleDTO: JobRoleBaseDTO
    {
        /// <summary>Gets or sets the role (Institution.JobRole.Id) of the token's institution.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The query of the Job Roles list: the shared paging, search (prefix of the name) and sort (name, category, displayOrder, status), and the optional status filter. Bound from
    /// the query string of JobRoleController.GetJobRoles.
    /// </summary>
    public class JobRoleQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter: true active, false inactive, null all.</summary>
        public bool? IsActive { get; set; }
    }
}
