namespace CatholicConnect.Event.Infrastructure.Models.Output.SupportData
{
    /// <summary>
    /// The identifier and the name of a support data row (Event.usp_SupportData_Manage ActionId 5): the narrowest base of the support data results.
    /// </summary>
    public class SupportDataResult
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
    /// One row for the edit form (Event.usp_SupportData_Manage ActionId 4): the columns of a list row plus its node. It is a type of its own, not
    /// SupportDataResult, because Dapper keeps one cached command setup per procedure name and row type, shared by QueryMultiple (the list, which reads
    /// SupportDataResult) and Query (this read): sharing it makes the second call lose its parameters.
    /// </summary>
    public class SupportDataEditResult: SupportDataResult
    {
        /// <summary>
        /// Gets or sets the node of the row.
        /// </summary>
        public int NodeId { get; set; }
    }

    /// <summary>
    /// One row of the country list (Event.usp_SupportData_Manage ActionId 6): the name, the code and whether the country has states.
    /// </summary>
    public class CountryResult: SupportDataResult
    {
        /// <summary>
        /// Gets or sets the country code; null when the country has none.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the country has active states.
        /// </summary>
        public bool HasStates { get; set; }
    }

    /// <summary>
    /// One row of the state list (Event.usp_SupportData_Manage ActionId 7): the name, the code and the country.
    /// </summary>
    public class StateResult: SupportDataResult
    {
        /// <summary>
        /// Gets or sets the state code; null when the state has none.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the country of the state.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the name of the country of the state.
        /// </summary>
        public string CountryName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Event.usp_SupportData_Manage.
    /// </summary>
    public class SupportDataSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a SupportDataSaveStatus
        /// (0 is NotFound).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Event.usp_SupportData_Manage (an add returns the new id when positive).
    /// </summary>
    public enum SupportDataSaveStatus
    {
        /// <summary>The name already exists in the list of the parish.</summary>
        NameExists = -1,

        /// <summary>The row is a system row (a status the event lifecycle depends on) and cannot be deleted.</summary>
        SystemRow = -3,

        /// <summary>The row is in use and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The row does not exist in the parish and node.</summary>
        NotFound = 0,

        /// <summary>The row was updated or deleted.</summary>
        Done = 1
    }
}
