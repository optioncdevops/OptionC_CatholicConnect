namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.SupportData
{
    /// <summary>
    /// The identifier and the name of a Data Acquisition row: also one entry of the country select of the State modal
    /// (ParishAcutis.usp_SupportData_Manage ActionId 6).
    /// </summary>
    public class SupportDataBaseResult
    {
        /// <summary>
        /// Gets or sets the row identifier (dbo.Role.Id, dbo.Country.Id or dbo.State.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the role, country or state.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of a Data Acquisition list (ParishAcutis.usp_SupportData_Manage ActionId 5): the name plus the two
    /// flags the screen needs to enable Edit and Delete, and the country of a state.
    /// </summary>
    public class SupportDataResult: SupportDataBaseResult
    {
        /// <summary>
        /// Gets or sets the country of a state (dbo.Country.Id); null for the other nodes.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name of a state; null for the other nodes.
        /// </summary>
        public string? CountryName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row is read only: a role the business rules use, or a role of the other role type. Edit and Delete
        /// are refused for it.
        /// </summary>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether another record refers to the row (a user, a diocese, a parish, a state, a right). Delete is refused
        /// for it; a rename is still allowed.
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// One row for the edit modal (ParishAcutis.usp_SupportData_Manage ActionId 4): the columns of a list row. It is a type of its own, not
    /// SupportDataResult, because Dapper keeps one cached command setup per procedure name and row type, shared by QueryMultiple (the list,
    /// ActionId 5, which reads SupportDataResult) and Query (this read): sharing it makes the second call lose its parameters.
    /// </summary>
    public class SupportDataEditResult: SupportDataResult
    {
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of ParishAcutis.usp_SupportData_Manage.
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
    /// The result codes of the add, update and delete actions of ParishAcutis.usp_SupportData_Manage (an add returns the new id when positive).
    /// </summary>
    public enum SupportDataSaveStatus
    {
        /// <summary>The name already exists in the node (in the country, for a state).</summary>
        NameExists = -1,

        /// <summary>The role is a system role (read only).</summary>
        SystemRole = -2,

        /// <summary>The role belongs to another role type than the node.</summary>
        OtherRoleType = -3,

        /// <summary>The row is in use and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The country does not exist or is not active.</summary>
        InvalidCountry = -5,

        /// <summary>A state that is in use cannot move to another country.</summary>
        CountryLocked = -6,

        /// <summary>The row does not exist.</summary>
        NotFound = 0,

        /// <summary>The row was updated or deleted.</summary>
        Done = 1
    }
}
