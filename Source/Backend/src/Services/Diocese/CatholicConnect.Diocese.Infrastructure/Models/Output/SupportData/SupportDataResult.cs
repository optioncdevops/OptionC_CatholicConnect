namespace CatholicConnect.Diocese.Infrastructure.Models.Output.SupportData
{
    /// <summary>
    /// The identifier and the name of a row of a Data Acquisition list: the narrowest base of its results.
    /// </summary>
    public class SupportDataBaseResult
    {
        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of a Data Acquisition list (Diocese.usp_SupportData_Manage ActionId 5): the name, the education level (the Program list only), whether the row is a global one
    /// that the diocese cannot change and whether a live account uses the role.
    /// </summary>
    public class SupportDataResult: SupportDataBaseResult
    {
        /// <summary>
        /// Gets or sets the education level of a program (dbo.EducationLevel.Id), or null for any other list.
        /// </summary>
        public int? EducationLevelId { get; set; }

        /// <summary>
        /// Gets or sets the name of the education level of a program, or null for any other list.
        /// </summary>
        public string? EducationLevelName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row is read only: a global role, or a row of a global lookup list (always true for the lists 2 to 5).
        /// </summary>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets a value indicating whether the row is a default one every diocese shares: the same value as <see cref="IsSystem"/>, answered under both names so a page can use either.
        /// </summary>
        public bool IsDefault => IsSystem;

        /// <summary>
        /// Gets or sets a value indicating whether a live account holds the role (so it cannot be deleted); always false for the lists 2 to 5.
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// The single row read by id (Diocese.usp_SupportData_Manage ActionId 4). It has its own type so that the list call and the by-id call of the same procedure never
    /// share a cached Dapper command setup (a shared row type can make the by-id call lose its parameters).
    /// </summary>
    public class SupportDataEditResult: SupportDataResult
    {
    }

    /// <summary>
    /// The outcome row of the insert, update and delete actions of Diocese.usp_SupportData_Manage.
    /// </summary>
    public class SupportDataSaveResult
    {
        /// <summary>
        /// Gets or sets the outcome: for an insert the new id (greater than 0), otherwise 1 done or a SupportDataSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome codes of the insert, update and delete actions of Diocese.usp_SupportData_Manage.
    /// </summary>
    public enum SupportDataSaveStatus
    {
        /// <summary>The list is a global lookup that a diocese cannot change.</summary>
        ReadOnlyList = -6,

        /// <summary>The role is in use by a live account.</summary>
        InUse = -4,

        /// <summary>The role is a global (system) role that a diocese cannot rename or delete.</summary>
        SystemRole = -2,

        /// <summary>A role with the name already exists (among the diocese's roles or the global roles).</summary>
        NameExists = -1,

        /// <summary>The row does not exist in the diocese.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
