namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationPresence
{
    /// <summary>
    /// A congregation of the master offered by the search of the Add Congregation dialog: the identifier, the name and the abbreviation;
    /// mapped by Dapper from dbo.usp_CongregationPresence_Manage ActionId 7 (master options).
    /// </summary>
    public class CongregationMasterOptionResult
    {
        /// <summary>Gets or sets the congregation identifier (dbo.Congregation.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }
    }

    /// <summary>
    /// A province of a congregation for the Province select (dbo.usp_CongregationPresence_Manage ActionId 8).
    /// </summary>
    public class CongregationProvinceOptionResult
    {
        /// <summary>Gets or sets the province identifier (dbo.CongregationProvince.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the province name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns every presence output shows: the presence, its congregation and province, the arrival and the status.
    /// </summary>
    public class CongregationPresenceBaseResult
    {
        /// <summary>Gets or sets the presence identifier (dbo.CongregationPresence.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the congregation of the master.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the province, or null.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the province name, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the arrival date, or null.</summary>
        public DateTime? ArrivedOn { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 Withdrawn.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// One row of the congregations list of a diocese and type. Mapped by Dapper from result 1 of dbo.usp_CongregationPresence_Manage (ActionId 5), with its own row
    /// type so the detail (ActionId 4) gets a separate class (backend Dapper pitfall).
    /// </summary>
    public class CongregationPresenceListResult: CongregationPresenceBaseResult
    {
        /// <summary>Gets or sets the number of live houses of the presence (version 2 of the procedure, script 151).</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of live members of the presence (version 3 of the procedure, script 155).</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of live members away now (an absence started, not returned; version 4 of the procedure, script 306).</summary>
        public int AwayNowCount { get; set; }
    }

    /// <summary>
    /// One congregation present in the diocese with everything the Congregation Details page and the edit form show: the presence (dates, status, agreement, contact,
    /// notes), the read-only card of the master and the counts of the tabs. Mapped by Dapper from dbo.usp_CongregationPresence_Manage ActionId 4 (version 2, script 151).
    /// </summary>
    public class CongregationPresenceDetailResult: CongregationPresenceBaseResult
    {
        /// <summary>Gets or sets the type of the congregation: 1 Men, 2 Women.</summary>
        public byte CongregationType { get; set; }

        /// <summary>Gets or sets the withdrawal date, or null.</summary>
        public DateTime? WithdrawnOn { get; set; }

        /// <summary>Gets or sets the date the agreement was signed, or null.</summary>
        public DateTime? AgreementSignedOn { get; set; }

        /// <summary>Gets or sets the last day of the agreement, or null.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets the diocese's contact, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact's e-mail address, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact's phone number, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the canonical right of the master: 1 Pontifical, 2 Diocesan.</summary>
        public byte CanonicalRight { get; set; }

        /// <summary>Gets or sets the form of the master: 1 Religious Institute, 2 Society Of Apostolic Life.</summary>
        public byte InstituteForm { get; set; }

        /// <summary>Gets or sets whether a men's congregation is clerical (null for women or when unknown).</summary>
        public bool? IsClerical { get; set; }

        /// <summary>Gets or sets the home diocese of a congregation of diocesan right, or null.</summary>
        public string? HomeDioceseName { get; set; }

        /// <summary>Gets or sets the founder, or null.</summary>
        public string? Founder { get; set; }

        /// <summary>Gets or sets the place of foundation, or null.</summary>
        public string? FoundedPlace { get; set; }

        /// <summary>Gets or sets the year of foundation, or null.</summary>
        public short? FoundedYear { get; set; }

        /// <summary>Gets or sets the charism (plain text), or null.</summary>
        public string? Charism { get; set; }

        /// <summary>Gets or sets the feast day, or null.</summary>
        public string? FeastDay { get; set; }

        /// <summary>Gets or sets the address of the generalate, or null.</summary>
        public string? GeneralateAddress { get; set; }

        /// <summary>Gets or sets the city of the generalate, or null.</summary>
        public string? GeneralateCity { get; set; }

        /// <summary>Gets or sets the country of the generalate, or null.</summary>
        public string? GeneralateCountryName { get; set; }

        /// <summary>Gets or sets the website of the master, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the number of live houses of the presence.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of current parish links of the presence.</summary>
        public int ParishCount { get; set; }

        /// <summary>Gets or sets the number of live documents of the presence.</summary>
        public int DocumentCount { get; set; }

        /// <summary>Gets or sets the number of live members of the presence (version 3 of the procedure, script 155).</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of live members away now (version 4 of the procedure, script 306).</summary>
        public int AwayNowCount { get; set; }

        /// <summary>Gets or sets the number of live works of the presence (version 5 of the procedure, script 332).</summary>
        public int WorkCount { get; set; }
    }

    /// <summary>
    /// An active congregation present in the diocese for a select (dbo.usp_CongregationPresence_Manage ActionId 6).
    /// </summary>
    public class CongregationPresenceOptionResult
    {
        /// <summary>Gets or sets the presence identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }
    }

    /// <summary>
    /// One row of a fixed lookup of the module for a select: a house type (dbo.CongregationHouseType) or a document type (dbo.CongregationDocumentType).
    /// </summary>
    public class CongregationLookupOptionResult
    {
        /// <summary>Gets or sets the identifier (fixed, seeded by script 149).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
