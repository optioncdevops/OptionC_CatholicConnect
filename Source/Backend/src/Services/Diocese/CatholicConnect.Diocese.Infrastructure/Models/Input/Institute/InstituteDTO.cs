namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Institute
{
    /// <summary>
    /// The editable columns every institute save sends (add and update). The diocese and the audit columns are never part of the body.
    /// </summary>
    public class InstituteBaseDTO
    {
        /// <summary>
        /// Gets or sets the institute code (Institute Id on the form), unique among the institutes of the diocese.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the institute name, unique among the institutes of the diocese.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets who manages the institute: 1 Religious Men, 2 Religious Women.
        /// </summary>
        public int ManageBy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the institute is active.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to add an institute. Bound from the request body of InstituteController.SaveInstitute.
    /// </summary>
    public class InstituteDTO: InstituteBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update an institute: the editable columns plus the identifier. Bound from the request body of InstituteController.UpdateInstitute.
    /// </summary>
    public class InstituteUpdateDTO: InstituteBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the institute to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the institute list: paging, search (prefix of the name or the code) and sort (code, name, manageBy, isActive).
    /// Bound from the query string of InstituteController.GetInstitutes.
    /// </summary>
    public class InstituteQueryDTO: PagedQueryDTO
    {
    }
}
