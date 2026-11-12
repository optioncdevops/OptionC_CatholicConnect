namespace CatholicConnect.Parish.Infrastructure.Models.Output.SupportData
{
    /// <summary>
    /// The identifier and the name of a Data Acquisition row: also one entry of the study level select of the Program modal
    /// (Parish.usp_SupportData_Manage ActionId 6).
    /// </summary>
    public class SupportDataBaseResult
    {
        /// <summary>
        /// Gets or sets the row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the row.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of a Data Acquisition list (Parish.usp_SupportData_Manage ActionId 5): the name plus the two flags the screen needs to enable Edit
    /// and Delete, and the study level of a program.
    /// </summary>
    public class SupportDataResult: SupportDataBaseResult
    {
        /// <summary>
        /// Gets or sets the study level of a program (Parish.StudyLevel.Id); null for the other nodes.
        /// </summary>
        public int? StudyLevelId { get; set; }

        /// <summary>
        /// Gets or sets the study level name of a program; null for the other nodes.
        /// </summary>
        public string? StudyLevelName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row is read only: a global role shown in the User Role node. Edit and Delete are refused for it.
        /// </summary>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether another record refers to the row (a user or a right for a role, a program for a study level). Delete is
        /// refused for it; a rename is still allowed.
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// One row for the edit modal (Parish.usp_SupportData_Manage ActionId 4): the columns of a list row. It is a type of its own, not SupportDataResult,
    /// because Dapper keeps one cached command setup per procedure name and row type, shared by QueryMultiple (the list, ActionId 5, which reads
    /// SupportDataResult) and Query (this read): sharing it makes the second call lose its parameters.
    /// </summary>
    public class SupportDataEditResult: SupportDataResult
    {
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_SupportData_Manage.
    /// </summary>
    public class SupportDataSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a negative SupportDataSaveStatus
        /// (0 is NotFound).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Parish.usp_SupportData_Manage (an add returns the new id when positive).
    /// </summary>
    public enum SupportDataSaveStatus
    {
        /// <summary>The name already exists in the list of the parish.</summary>
        NameExists = -1,

        /// <summary>The role is a global role (read only).</summary>
        SystemRole = -2,

        /// <summary>The row is in use and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The study level does not belong to the parish.</summary>
        InvalidStudyLevel = -5,

        /// <summary>The row does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>The row was updated or deleted.</summary>
        Done = 1
    }
}
