namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One Baptism Certificate: the entry (result set 1 of Parish.usp_Baptism_Manage ActionId 7) with the parish header of its base class (result set 2),
    /// flattened into one row so the ObjectDataSource of BaptismCertificateReport binds every field by name.
    /// </summary>
    public class BaptismCertificateReportResult: CertificatePersonResult
    {
        /// <summary>Gets or sets the baptism name.</summary>
        public string? BaptismName { get; set; }

        /// <summary>Gets or sets the date of birth, or null when none was entered.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the place of birth.</summary>
        public string? PlaceOfBirth { get; set; }

        /// <summary>Gets or sets the date of baptism.</summary>
        public DateTime BaptismDate { get; set; }

        /// <summary>Gets or sets the godfather's name.</summary>
        public string? GodfatherName { get; set; }

        /// <summary>Gets or sets the godmother's name.</summary>
        public string? GodmotherName { get; set; }
    }
}
