namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The parish header of the Baptism Certificate (result set 2 of Parish.usp_Baptism_Manage ActionId 7). The DevExpress report binds these properties by name.
    /// </summary>
    public class BaptismCertificateParishResult
    {
        /// <summary>Gets or sets the parish name (the "Church" of the certificate when the entry has no place, and the seal).</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the parish (the seal).</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the diocese of the parish.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the name of the parish priest (the "Church Representative's Signature").</summary>
        public string? PastorName { get; set; }
    }

    /// <summary>
    /// One Baptism Certificate: the entry (result set 1 of Parish.usp_Baptism_Manage ActionId 7) with the parish header of its base class (result set 2),
    /// flattened into one row so the ObjectDataSource of BaptismCertificateReport binds every field by name.
    /// </summary>
    public class BaptismCertificateReportResult: BaptismCertificateParishResult
    {
        /// <summary>Gets or sets the entry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the baptism id (register code).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the baptism name.</summary>
        public string? BaptismName { get; set; }

        /// <summary>Gets or sets the date of birth, or null when none was entered.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the place of birth.</summary>
        public string? PlaceOfBirth { get; set; }

        /// <summary>Gets or sets the father's name.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name.</summary>
        public string? MotherName { get; set; }

        /// <summary>Gets or sets the date of baptism.</summary>
        public DateTime BaptismDate { get; set; }

        /// <summary>Gets or sets the place (church) of baptism.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the minister (the officiant).</summary>
        public string? MinisterName { get; set; }

        /// <summary>Gets or sets the godfather's name.</summary>
        public string? GodfatherName { get; set; }

        /// <summary>Gets or sets the godmother's name.</summary>
        public string? GodmotherName { get; set; }
    }
}
