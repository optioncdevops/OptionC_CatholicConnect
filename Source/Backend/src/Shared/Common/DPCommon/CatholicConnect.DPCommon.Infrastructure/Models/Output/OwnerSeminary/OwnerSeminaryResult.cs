namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.OwnerSeminary
{
    /// <summary>
    /// The columns every seminary answer of the Seminaries page shows.
    /// </summary>
    public class OwnerSeminaryBaseResult
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the seminary name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public byte SeminaryType { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the diocese where the seminary stands.</summary>
        public string? LocatedInDioceseName { get; set; }

        /// <summary>Gets or sets the owner: the diocese or the congregation.</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the seminary is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller owns the seminary (false: it only stands in the caller's diocese, read only).</summary>
        public bool IsOwned { get; set; }
    }

    /// <summary>
    /// One row of the Seminaries list.
    /// </summary>
    public class OwnerSeminaryListResult: OwnerSeminaryBaseResult
    {
        /// <summary>Gets or sets the number of seminarians in formation (Active, On Leave, Ordained Deacon).</summary>
        public int SeminarianCount { get; set; }

        /// <summary>Gets or sets the name of the seminary's Administrator.</summary>
        public string AdminName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One seminary with every field of the Edit Seminary form and its Administrator (read only here).
    /// </summary>
    public class OwnerSeminaryResult: OwnerSeminaryBaseResult
    {
        /// <summary>Gets or sets the owner type: 1 Diocese, 2 Congregation.</summary>
        public byte OwnerType { get; set; }

        /// <summary>Gets or sets the province of a congregation owner, or null.</summary>
        public string? OwnerProvinceName { get; set; }

        /// <summary>Gets or sets the diocese where the seminary stands.</summary>
        public int LocatedInDioceseId { get; set; }

        /// <summary>Gets or sets the date the seminary was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets when the seminary record was created (Seminary.Seminary.CreatedAt, UTC), shown as Created On.</summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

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

        /// <summary>Gets or sets the Administrator's first name.</summary>
        public string? AdminFirstName { get; set; }

        /// <summary>Gets or sets the Administrator's last name.</summary>
        public string? AdminLastName { get; set; }

        /// <summary>Gets or sets the Administrator's sign-in e-mail.</summary>
        public string? AdminEmail { get; set; }

        /// <summary>Gets or sets the Administrator's mobile number, or null.</summary>
        public string? AdminMobile { get; set; }

        /// <summary>Gets or sets the stages offered.</summary>
        public List<int> StageIds { get; set; } = [];
    }

    /// <summary>
    /// One choice of a list of the Seminaries form (a diocese or a country).
    /// </summary>
    public class OwnerSeminaryOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name shown.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One state of the State list, with its country (the list is filtered by the chosen country).
    /// </summary>
    public class OwnerSeminaryStateOptionResult: OwnerSeminaryOptionResult
    {
        /// <summary>Gets or sets the country of the state.</summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// One country of the Country list, with its ISO two-letter code (the form shows "Name (Code)").
    /// </summary>
    public class OwnerSeminaryCountryOptionResult: OwnerSeminaryOptionResult
    {
        /// <summary>Gets or sets the ISO two-letter code of the country.</summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// The lists of the Add and Edit Seminary form.
    /// </summary>
    public class OwnerSeminaryOptionsResult
    {
        /// <summary>Gets or sets the dioceses (Located In Diocese).</summary>
        public List<OwnerSeminaryOptionResult> Dioceses { get; set; } = [];

        /// <summary>Gets or sets the active states.</summary>
        public List<OwnerSeminaryStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the active countries.</summary>
        public List<OwnerSeminaryCountryOptionResult> Countries { get; set; } = [];
    }
}
