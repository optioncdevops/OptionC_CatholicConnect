namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Seminary
{
    /// <summary>
    /// The columns every seminary answer of the Acutis Seminaries page shows (Seminary.usp_AcutisSeminary_Manage actions 1 and 2).
    /// </summary>
    public class AcutisSeminaryBaseResult
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the seminary name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public byte SeminaryType { get; set; }

        /// <summary>Gets or sets the owner type: 1 Diocese, 2 Congregation.</summary>
        public byte OwnerType { get; set; }

        /// <summary>Gets or sets the owner name: the diocese or the congregation.</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the diocese where the seminary stands, or null.</summary>
        public string? LocatedInDioceseName { get; set; }

        /// <summary>Gets or sets the number of seminarians in formation (Active, On Leave, Ordained Deacon).</summary>
        public int SeminarianCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the seminary is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One row of the Acutis Seminaries list.
    /// </summary>
    public class AcutisSeminaryListResult: AcutisSeminaryBaseResult
    {
        /// <summary>Gets or sets the name of the seminary's Administrator.</summary>
        public string AdminName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One seminary with every field of the Edit Seminary form, its owner, its Administrator (read only), its stages and its ownership transfers.
    /// </summary>
    public class AcutisSeminaryResult: AcutisSeminaryBaseResult
    {
        /// <summary>Gets or sets the owning diocese, or null when a congregation owns the seminary.</summary>
        public int? OwnerDioceseId { get; set; }

        /// <summary>Gets or sets the owning congregation, or null when a diocese owns the seminary.</summary>
        public int? OwnerCongregationId { get; set; }

        /// <summary>Gets or sets the province of the owning congregation, or null.</summary>
        public int? OwnerProvinceId { get; set; }

        /// <summary>Gets or sets the name of the province of the owning congregation, or null.</summary>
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

        /// <summary>Gets or sets the Administrator's first name, or null.</summary>
        public string? AdminFirstName { get; set; }

        /// <summary>Gets or sets the Administrator's last name, or null.</summary>
        public string? AdminLastName { get; set; }

        /// <summary>Gets or sets the Administrator's sign-in e-mail, or null.</summary>
        public string? AdminEmail { get; set; }

        /// <summary>Gets or sets the Administrator's mobile number, or null.</summary>
        public string? AdminMobile { get; set; }

        /// <summary>Gets or sets the stages offered (result set 2).</summary>
        public List<int> StageIds { get; set; } = [];

        /// <summary>Gets or sets the ownership transfers, newest first (result set 3).</summary>
        public List<AcutisSeminaryTransferResult> Transfers { get; set; } = [];
    }

    /// <summary>
    /// One ownership transfer of a seminary (Seminary.OwnershipTransfer).
    /// </summary>
    public class AcutisSeminaryTransferResult
    {
        /// <summary>Gets or sets the Seminary.OwnershipTransfer identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the date the transfer took effect.</summary>
        public DateTime EffectiveDate { get; set; }

        /// <summary>Gets or sets the former owner type: 1 Diocese, 2 Congregation.</summary>
        public byte FromOwnerType { get; set; }

        /// <summary>Gets or sets the former owner name.</summary>
        public string FromOwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the new owner type: 1 Diocese, 2 Congregation.</summary>
        public byte ToOwnerType { get; set; }

        /// <summary>Gets or sets the new owner name.</summary>
        public string ToOwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the reason of the transfer.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets when the transfer was recorded (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One choice of a list of the Acutis Seminaries forms (a diocese, a congregation or a country).
    /// </summary>
    public class AcutisSeminaryOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name shown.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One province of the Province list, with its congregation (the list is filtered by the chosen congregation).
    /// </summary>
    public class AcutisSeminaryProvinceOptionResult: AcutisSeminaryOptionResult
    {
        /// <summary>Gets or sets the congregation of the province.</summary>
        public int CongregationId { get; set; }
    }

    /// <summary>
    /// One state of the State list, with its country (the list is filtered by the chosen country).
    /// </summary>
    public class AcutisSeminaryStateOptionResult: AcutisSeminaryOptionResult
    {
        /// <summary>Gets or sets the country of the state.</summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// One country of the Country list, with its ISO two-letter code (the form shows "Name (Code)").
    /// </summary>
    public class AcutisSeminaryCountryOptionResult: AcutisSeminaryOptionResult
    {
        /// <summary>Gets or sets the ISO two-letter code of the country.</summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// The lists of the Acutis Add, Edit and Transfer Ownership forms (Seminary.usp_AcutisSeminary_Manage action 7, five result sets).
    /// </summary>
    public class AcutisSeminaryOptionsResult
    {
        /// <summary>Gets or sets the dioceses that are not deleted or closed (owner and Located In Diocese).</summary>
        public List<AcutisSeminaryOptionResult> Dioceses { get; set; } = [];

        /// <summary>Gets or sets the active congregations.</summary>
        public List<AcutisSeminaryOptionResult> Congregations { get; set; } = [];

        /// <summary>Gets or sets the active provinces with their congregation.</summary>
        public List<AcutisSeminaryProvinceOptionResult> Provinces { get; set; } = [];

        /// <summary>Gets or sets the active states with their country.</summary>
        public List<AcutisSeminaryStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the active countries.</summary>
        public List<AcutisSeminaryCountryOptionResult> Countries { get; set; } = [];
    }
}
