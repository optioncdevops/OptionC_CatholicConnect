namespace CatholicConnect.Seminary.Infrastructure.Models.Output.SeminaryProfile
{
    /// <summary>
    /// The entered seminary as Administration > Seminary Profile shows it: the fields the Admin may change and, read only, the owner, the located-in diocese and the status.
    /// </summary>
    public class SeminaryProfileResult
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the seminary name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public byte SeminaryType { get; set; }

        /// <summary>Gets or sets the owner type: 1 Diocese, 2 Congregation (read only).</summary>
        public byte OwnerType { get; set; }

        /// <summary>Gets or sets the owner (read only).</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the province of a congregation owner, or null (read only).</summary>
        public string? OwnerProvinceName { get; set; }

        /// <summary>Gets or sets the diocese where the seminary stands (read only).</summary>
        public string? LocatedInDioceseName { get; set; }

        /// <summary>Gets or sets the date the seminary was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets when the seminary record was created (Seminary.Seminary.CreatedAt, UTC), shown as Created On.</summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the county, or null.</summary>
        public string? County { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state name, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the ZIP code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the phone, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the fax, or null.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets the seminary e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the month the academic year starts.</summary>
        public byte AcademicYearStartMonth { get; set; }

        /// <summary>Gets or sets a value indicating whether the seminary is active (read only).</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the current academic year, or null when none is set.</summary>
        public string? CurrentAcademicYear { get; set; }

        /// <summary>Gets or sets the stages offered.</summary>
        public List<int> StageIds { get; set; } = [];
    }
}
