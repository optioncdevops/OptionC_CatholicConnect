namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Institution
{
    /// <summary>
    /// One row of the platform admin's institution list across every diocese (ParishAcutis.usp_Institution_Get action 1). No staff contact data: the head is given
    /// by name and job role only, the staff are counted.
    /// </summary>
    public class InstitutionListResult
    {
        /// <summary>
        /// Gets or sets the institution identifier (dbo.Institution.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the institution name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the institution code, or null.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the diocese (the territory) of the institution.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the institution type (dbo.InstitutionType.Id).
        /// </summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>
        /// Gets or sets the institution type name.
        /// </summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the owner kind: 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic.
        /// </summary>
        public byte SponsorKind { get; set; }

        /// <summary>
        /// Gets or sets the owner name: the diocese, the parish, the congregation, or "Independent Catholic".
        /// </summary>
        public string? OwnerName { get; set; }

        /// <summary>
        /// Gets or sets the parish the institution lies in, or null.
        /// </summary>
        public int? LocatedInParishId { get; set; }

        /// <summary>
        /// Gets or sets the name of the parish the institution lies in, or null.
        /// </summary>
        public string? LocatedInParishName { get; set; }

        /// <summary>
        /// Gets or sets the name of the head of the institution (the current staff row whose job role has the category Head, IN32), or null when there is none.
        /// </summary>
        public string? HeadName { get; set; }

        /// <summary>
        /// Gets or sets the job role of the head, or null when there is no head.
        /// </summary>
        public string? HeadJobRoleName { get; set; }

        /// <summary>
        /// Gets or sets the number of current staff rows.
        /// </summary>
        public int StaffCount { get; set; }

        /// <summary>
        /// Gets or sets the date the institution was established, or null.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the date the institution was closed, or null.
        /// </summary>
        public DateTime? ClosedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the institution is active (false when closed).
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One institution, read only (ParishAcutis.usp_Institution_Get action 2, first result set): the list columns plus the other owner fields, the institution's own
    /// fields (address, phone, e-mail, website, motto, vision, mission) and the counts. No staff contact data.
    /// </summary>
    public class InstitutionDetailResult: InstitutionListResult
    {
        /// <summary>
        /// Gets or sets the date of the Catholic recognition of an independent institution, or null.
        /// </summary>
        public DateTime? CatholicRecognitionOn { get; set; }

        /// <summary>
        /// Gets or sets the reason the institution was closed, or null.
        /// </summary>
        public string? ClosedReason { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country name, or null.
        /// </summary>
        public string? CountryName { get; set; }

        /// <summary>
        /// Gets or sets the institution's phone, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the institution's e-mail, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the institution's website, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the motto, or null.
        /// </summary>
        public string? Motto { get; set; }

        /// <summary>
        /// Gets or sets the vision, or null.
        /// </summary>
        public string? Vision { get; set; }

        /// <summary>
        /// Gets or sets the mission, or null.
        /// </summary>
        public string? Mission { get; set; }

        /// <summary>
        /// Gets or sets the number of open supporting parishes.
        /// </summary>
        public int SupportingParishCount { get; set; }

        /// <summary>
        /// Gets or sets the number of documents of the institution.
        /// </summary>
        public int DocumentCount { get; set; }
    }

    /// <summary>
    /// An open supporting parish of an institution (ParishAcutis.usp_Institution_Get action 2, second result set).
    /// </summary>
    public class InstitutionSupportingParishResult
    {
        /// <summary>
        /// Gets or sets the parish identifier.
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the main parish of a mission, or null for a main parish.
        /// </summary>
        public string? MainParishName { get; set; }

        /// <summary>
        /// Gets or sets the date the support started.
        /// </summary>
        public DateTime StartedOn { get; set; }
    }

    /// <summary>
    /// The read-only details page data: the institution and its open supporting parishes.
    /// </summary>
    public class InstitutionViewResult
    {
        /// <summary>
        /// Gets or sets the institution.
        /// </summary>
        public InstitutionDetailResult Institution { get; set; } = new();

        /// <summary>
        /// Gets or sets the open supporting parishes, by name.
        /// </summary>
        public IReadOnlyList<InstitutionSupportingParishResult> SupportingParishes { get; set; } = [];
    }

    /// <summary>
    /// One choice of a filter of the institution list: an identifier and its name.
    /// </summary>
    public class InstitutionOptionResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The filter choices of the institution list (ParishAcutis.usp_Institution_Get action 3).
    /// </summary>
    public class InstitutionOptionsResult
    {
        /// <summary>
        /// Gets or sets the live dioceses, by name.
        /// </summary>
        public IReadOnlyList<InstitutionOptionResult> Dioceses { get; set; } = [];

        /// <summary>
        /// Gets or sets the active institution types, in their sort order.
        /// </summary>
        public IReadOnlyList<InstitutionOptionResult> InstitutionTypes { get; set; } = [];

        /// <summary>
        /// Gets or sets the owner kinds (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic).
        /// </summary>
        public IReadOnlyList<InstitutionOptionResult> OwnerKinds { get; set; } = [];
    }

    /// <summary>
    /// The totals of the register across every diocese (ParishAcutis.usp_Institution_Get action 4, first result set).
    /// </summary>
    public class InstitutionTotalsResult
    {
        /// <summary>
        /// Gets or sets the number of live institutions.
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Gets or sets the number of active institutions.
        /// </summary>
        public int ActiveCount { get; set; }

        /// <summary>
        /// Gets or sets the number of closed institutions.
        /// </summary>
        public int ClosedCount { get; set; }

        /// <summary>
        /// Gets or sets the number of dioceses with at least one institution.
        /// </summary>
        public int DioceseCount { get; set; }
    }

    /// <summary>
    /// The number of institutions of one owner kind (ParishAcutis.usp_Institution_Get action 4, second result set).
    /// </summary>
    public class InstitutionOwnerKindCountResult
    {
        /// <summary>
        /// Gets or sets the owner kind: 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic.
        /// </summary>
        public byte SponsorKind { get; set; }

        /// <summary>
        /// Gets or sets the owner kind name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of live institutions of the kind.
        /// </summary>
        public int InstitutionCount { get; set; }
    }

    /// <summary>
    /// The number of institutions of one diocese (ParishAcutis.usp_Institution_Get action 4, third result set: the dioceses with the most institutions).
    /// </summary>
    public class InstitutionDioceseCountResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of live institutions of the diocese.
        /// </summary>
        public int InstitutionCount { get; set; }
    }

    /// <summary>
    /// The dashboard figures of the register across every diocese: the totals, the count per owner kind and the dioceses with the most institutions.
    /// </summary>
    public class InstitutionSummaryResult: InstitutionTotalsResult
    {
        /// <summary>
        /// Gets or sets the count per owner kind (all four kinds, zero included).
        /// </summary>
        public IReadOnlyList<InstitutionOwnerKindCountResult> OwnerKinds { get; set; } = [];

        /// <summary>
        /// Gets or sets the dioceses with the most institutions, most first.
        /// </summary>
        public IReadOnlyList<InstitutionDioceseCountResult> TopDioceses { get; set; } = [];
    }
}
