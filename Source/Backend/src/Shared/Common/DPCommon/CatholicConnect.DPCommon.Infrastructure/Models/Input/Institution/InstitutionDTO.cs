namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.Institution
{
    /// <summary>
    /// The owner fields of an institution, shared by the add and the edit form (decision IN22: the institution's own fields are kept by the institution portal).
    /// </summary>
    public class InstitutionOwnerDTO
    {
        /// <summary>Gets or sets the institution name (unique in the diocese).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese's own code of the institution, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the institution type (dbo.InstitutionType.Id).</summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the owner kind (InstitutionSponsorKind): 1 Diocese or 4 Independent Catholic from the Diocese portal, 2 Parish from the Parish portal, 3 Congregation from the Congregation portal.</summary>
        public byte SponsorKind { get; set; }

        /// <summary>Gets or sets the owner parish of kind 2: the signed-in parish or one of its mission parishes (decision IN24); null for the other kinds.</summary>
        public int? SponsorParishId { get; set; }

        /// <summary>Gets or sets the owner presence of kind 3: an active presence of the signed-in congregation (dbo.CongregationPresence.Id, decision IN23); null for the other kinds.</summary>
        public int? SponsorPresenceId { get; set; }

        /// <summary>Gets or sets the parish the institution is located in, or null.</summary>
        public int? LocatedInParishId { get; set; }

        /// <summary>Gets or sets the date the diocese recognised an Independent Catholic institution (required for kind 4).</summary>
        public DateTime? CatholicRecognitionOn { get; set; }

        /// <summary>Gets or sets the date the institution was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }
    }

    /// <summary>
    /// The Add Institution form: the owner fields and the optional first Admin (decision IN8: recorded as a staff row; the account comes with phase IN2).
    /// </summary>
    public class InstitutionDTO: InstitutionOwnerDTO
    {
        /// <summary>Gets or sets the first name of the first Admin, or null.</summary>
        public string? AdminFirstName { get; set; }

        /// <summary>Gets or sets the last name of the first Admin, or null.</summary>
        public string? AdminLastName { get; set; }

        /// <summary>Gets or sets the e-mail of the first Admin, or null for no Admin yet.</summary>
        public string? AdminEmail { get; set; }
    }

    /// <summary>
    /// The Edit Institution form: the institution and its owner fields.
    /// </summary>
    public class InstitutionUpdateDTO: InstitutionOwnerDTO
    {
        /// <summary>Gets or sets the institution identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The list query of the Institutions page: paging, search (prefix of the name or the code), sort and the owner kind, type, status and owning presence filters.
    /// </summary>
    public class InstitutionQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the owner kind filter (1 to 4), or null for all.</summary>
        public byte? SponsorKind { get; set; }

        /// <summary>Gets or sets the type filter, or null for all.</summary>
        public int? InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the status filter: true open, false closed, null all.</summary>
        public bool? IsActive { get; set; }

        /// <summary>Gets or sets the tab of the Parish portal list (1 owned by the parish or its missions, 2 located in it, 3 supported by it), or null for all it reads; ignored for the Diocese and Congregation portals.</summary>
        public byte? ParishRelation { get; set; }

        /// <summary>Gets or sets the owning presence filter (dbo.CongregationPresence.Id): only the kind 3 institutions of that presence (the Institutions tab of the Diocese Congregation Details page), or null for all.</summary>
        public int? SponsorPresenceId { get; set; }
    }

    /// <summary>
    /// The similar-name check of the institution form (decision IN26).
    /// </summary>
    public class InstitutionSimilarQueryDTO
    {
        /// <summary>Gets or sets the name typed.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the institution being edited (left out of the answer), or null on add.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the owner presence chosen on the Congregation portal form (its diocese is searched); null on the Diocese and Parish portals.</summary>
        public int? SponsorPresenceId { get; set; }
    }

    /// <summary>
    /// The Close Institution dialog (decision IN21).
    /// </summary>
    public class InstitutionCloseDTO
    {
        /// <summary>Gets or sets the institution identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the date the institution closed.</summary>
        public DateTime? ClosedOn { get; set; }

        /// <summary>Gets or sets the reason, or null.</summary>
        public string? ClosedReason { get; set; }
    }

    /// <summary>
    /// The Add Supporting Parish dialog (decision IN12).
    /// </summary>
    public class InstitutionParishDTO
    {
        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the supporting parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the date the support started.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The End Support dialog of a supporting parish.
    /// </summary>
    public class InstitutionParishEndDTO
    {
        /// <summary>Gets or sets the link identifier (dbo.InstitutionParish.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the date the support ended.</summary>
        public DateTime? EndedOn { get; set; }
    }

    /// <summary>
    /// The upload of the Institutions import (decision IN28).
    /// </summary>
    public class InstitutionImportDTO
    {
        /// <summary>Gets or sets the Excel workbook (.xlsx) built from the template.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One row of the import as dbo.usp_InstitutionImport_Manage reads it from the @Rows JSON array (property names are the JSON keys; dates as yyyy-MM-dd).
    /// </summary>
    public class InstitutionImportRowDTO
    {
        /// <summary>Gets or sets the worksheet row number.</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the type name (a name of the Type List worksheet).</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner text: Diocese or Independent Catholic.</summary>
        public string OwnedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish name, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the established date as yyyy-MM-dd, or null.</summary>
        public string? EstablishedOn { get; set; }

        /// <summary>Gets or sets the recognition date as yyyy-MM-dd, or null.</summary>
        public string? RecognitionOn { get; set; }

        /// <summary>Gets or sets the Admin's first name, or null.</summary>
        public string? AdminFirstName { get; set; }

        /// <summary>Gets or sets the Admin's last name, or null.</summary>
        public string? AdminLastName { get; set; }

        /// <summary>Gets or sets the Admin's e-mail, or null.</summary>
        public string? AdminEmail { get; set; }
    }
}
