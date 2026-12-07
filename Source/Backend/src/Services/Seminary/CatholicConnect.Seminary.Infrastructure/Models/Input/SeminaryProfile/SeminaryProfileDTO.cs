namespace CatholicConnect.Seminary.Infrastructure.Models.Input.SeminaryProfile
{
    /// <summary>
    /// What the Admin may change on Administration > Seminary Profile (URD 7.11): the seminary details, its stages, its address and contact, the month the academic year starts and
    /// the current academic year. The owner, the located-in diocese, the Administrator and the status belong to the owner and are not here.
    /// </summary>
    public class SeminaryProfileDTO
    {
        /// <summary>Gets or sets the seminary name (unique among active seminaries).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public int SeminaryType { get; set; }

        /// <summary>Gets or sets the stages offered (1 to 4, or only 5 for a Minor Seminary).</summary>
        public List<int> StageIds { get; set; } = [];

        /// <summary>Gets or sets the date the seminary was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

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

        /// <summary>Gets or sets the ZIP code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the phone, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the fax, or null.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets the seminary e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the month the academic year starts (1 to 12; August in the US).</summary>
        public int AcademicYearStartMonth { get; set; }

        /// <summary>Gets or sets the current academic year ("2026-2027"), created when it does not exist yet.</summary>
        public string CurrentAcademicYear { get; set; } = string.Empty;
    }
}
