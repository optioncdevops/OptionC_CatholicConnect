namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One Holy Matrimony Certificate: the entry (result set 1 of Parish.usp_Matrimony_Manage ActionId 7) with the parish header of its base class (result set 2),
    /// flattened into one row so the ObjectDataSource of MatrimonyCertificateReport binds every field by name.
    /// </summary>
    public class MatrimonyCertificateReportResult: CertificateBaseResult
    {
        /// <summary>Gets or sets the groom's first name.</summary>
        public string GroomFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the groom's middle name.</summary>
        public string? GroomMiddleName { get; set; }

        /// <summary>Gets or sets the groom's last name.</summary>
        public string? GroomLastName { get; set; }

        /// <summary>Gets or sets the groom's date of birth, or null when none was entered.</summary>
        public DateTime? GroomDateOfBirth { get; set; }

        /// <summary>Gets or sets the groom's father's name.</summary>
        public string? GroomFatherName { get; set; }

        /// <summary>Gets or sets the groom's mother's name.</summary>
        public string? GroomMotherName { get; set; }

        /// <summary>Gets or sets the bride's first name.</summary>
        public string BrideFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bride's middle name.</summary>
        public string? BrideMiddleName { get; set; }

        /// <summary>Gets or sets the bride's last name.</summary>
        public string? BrideLastName { get; set; }

        /// <summary>Gets or sets the bride's date of birth, or null when none was entered.</summary>
        public DateTime? BrideDateOfBirth { get; set; }

        /// <summary>Gets or sets the bride's father's name.</summary>
        public string? BrideFatherName { get; set; }

        /// <summary>Gets or sets the bride's mother's name.</summary>
        public string? BrideMotherName { get; set; }

        /// <summary>Gets or sets the date of the marriage.</summary>
        public DateTime MarriageDate { get; set; }

        /// <summary>Gets or sets the first witness's name.</summary>
        public string? FirstWitnessName { get; set; }

        /// <summary>Gets or sets the second witness's name.</summary>
        public string? SecondWitnessName { get; set; }
    }
}
