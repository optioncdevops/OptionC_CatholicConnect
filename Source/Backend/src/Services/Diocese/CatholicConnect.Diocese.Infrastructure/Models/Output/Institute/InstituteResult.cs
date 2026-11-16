namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Institute
{
    /// <summary>
    /// An institute as the list shows it (Diocese.usp_Institute_Manage ActionId 5).
    /// </summary>
    public class InstituteSummaryResult
    {
        /// <summary>
        /// Gets or sets the institute identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the institute code (Institute Id on the screens).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the institute name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets who manages the institute: 1 Religious Men, 2 Religious Women.
        /// </summary>
        public int ManageBy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the institute is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// An institute with every field of the edit form (Diocese.usp_Institute_Manage ActionId 4). The edit form has the same columns as the list, but this stays
    /// a type of its own: Dapper caches the parameter reader of a procedure per parameter type and primary result type, and a list and a single-row read of
    /// the same procedure that shared one result type would share a cache entry that the list creates without parameters, so the single-row call would fail.
    /// </summary>
    public class InstituteResult: InstituteSummaryResult
    {
    }
    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Institute_Manage (an add returns the new id when positive).
    /// </summary>
    public enum InstituteSaveStatus
    {
        /// <summary>An institute with the same code exists in the diocese.</summary>
        CodeExists = -99,

        /// <summary>An institute with the same name exists in the diocese.</summary>
        NameExists = -98,

        /// <summary>The institute does not exist in the diocese.</summary>
        NotFound = 0,

        /// <summary>The institute was updated or deleted.</summary>
        Done = 1
    }
}
