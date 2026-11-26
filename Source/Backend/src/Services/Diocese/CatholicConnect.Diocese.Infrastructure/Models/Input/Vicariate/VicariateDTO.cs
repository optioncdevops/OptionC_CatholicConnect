namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Vicariate
{
    /// <summary>
    /// The editable columns every vicariate save sends (add and update). The diocese and the audit columns are never part of the body.
    /// </summary>
    public class VicariateBaseDTO
    {
        /// <summary>
        /// Gets or sets the vicariate name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicar general (vicar forane) of the vicariate (dbo.UserDetails.Id of an active pastor of the diocese), or null when the
        /// vicariate has none (the field is optional).
        /// </summary>
        public int? VicarId { get; set; }

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the mobile number, (999) 999-9999.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline number.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO to add a vicariate: the editable columns plus the code, which is required only when the diocese does not generate codes.
    /// Bound from the request body of VicariateController.SaveVicariate.
    /// </summary>
    public class VicariateDTO: VicariateBaseDTO
    {
        /// <summary>
        /// Gets or sets the vicariate code (Id on the form); ignored when the diocese generates codes.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a vicariate: the editable columns plus the identifier. The code is not changed by an update.
    /// Bound from the request body of VicariateController.UpdateVicariate.
    /// </summary>
    public class VicariateUpdateDTO: VicariateBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the vicariate to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to add parishes of the diocese to a vicariate ("Add Parish To The Vicariate" on the vicariate edit page).
    /// Bound from the request body of VicariateController.AddParishesToVicariate.
    /// </summary>
    public class VicariateParishDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the vicariate the parishes are added to.
        /// </summary>
        public int VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the identifiers of the parishes (dbo.Parish.Id of main parishes of the diocese) to add to the vicariate.
        /// </summary>
        public List<int> ParishIds { get; set; } = [];
    }

    /// <summary>
    /// Query of the vicariate list: paging, search (prefix of the name or the code) and sort
    /// (code, name, vicarName, establishedOn, email). Bound from the query string of VicariateController.GetVicariates.
    /// </summary>
    public class VicariateQueryDTO: PagedQueryDTO
    {
    }
}
