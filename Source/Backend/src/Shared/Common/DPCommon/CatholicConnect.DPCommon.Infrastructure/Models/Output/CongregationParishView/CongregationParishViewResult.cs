namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationParishView
{
    /// <summary>
    /// The congregation columns every Parish view output shows: the presence and the master's name, abbreviation and type.
    /// </summary>
    public class CongregationParishViewBaseResult
    {
        /// <summary>Gets or sets the presence identifier (dbo.CongregationPresence.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the congregation (dbo.Congregation.Id).</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type (1 Men, 2 Women).</summary>
        public byte CongregationType { get; set; }

        /// <summary>Gets or sets the open link to the parish (1 Serves In, 2 Entrusted), or null without a link.</summary>
        public byte? LinkKind { get; set; }

        /// <summary>Gets or sets the start of the open link, or null.</summary>
        public DateTime? LinkStartedOn { get; set; }
    }

    /// <summary>
    /// One row of the Congregations tab (result 1 of dbo.usp_CongregationParishView_Get ActionId 1): a congregation related to the parish with its counts there.
    /// </summary>
    public class CongregationParishViewListResult: CongregationParishViewBaseResult
    {
        /// <summary>Gets or sets the number of live houses of the congregation located in the parish.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of live works of the congregation located in the parish.</summary>
        public int WorkCount { get; set; }

        /// <summary>Gets or sets the number of its members currently serving in the parish, its institutions or works.</summary>
        public int ServingCount { get; set; }
    }

    /// <summary>
    /// The profile of a congregation related to the parish (result 1 of dbo.usp_CongregationParishView_Get ActionId 3): the master card, the province, the arrival in the
    /// diocese, the diocese's contact and the open link with its agreement end.
    /// </summary>
    public class CongregationParishViewProfileResult: CongregationParishViewBaseResult
    {
        /// <summary>Gets or sets the canonical right (1 Pontifical, 2 Diocesan).</summary>
        public byte CanonicalRight { get; set; }

        /// <summary>Gets or sets the form (1 Religious Institute, 2 Society Of Apostolic Life).</summary>
        public byte InstituteForm { get; set; }

        /// <summary>Gets or sets a value indicating whether a men's congregation is clerical, or null for women.</summary>
        public bool? IsClerical { get; set; }

        /// <summary>Gets or sets the founder, or null.</summary>
        public string? Founder { get; set; }

        /// <summary>Gets or sets the founding place, or null.</summary>
        public string? FoundedPlace { get; set; }

        /// <summary>Gets or sets the founding year, or null.</summary>
        public short? FoundedYear { get; set; }

        /// <summary>Gets or sets the charism, or null.</summary>
        public string? Charism { get; set; }

        /// <summary>Gets or sets the feast day, or null.</summary>
        public string? FeastDay { get; set; }

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the province name, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the generalate city, or null.</summary>
        public string? GeneralateCity { get; set; }

        /// <summary>Gets or sets the generalate country name, or null.</summary>
        public string? GeneralateCountryName { get; set; }

        /// <summary>Gets or sets the date the congregation arrived in the diocese, or null.</summary>
        public DateTime? ArrivedOn { get; set; }

        /// <summary>Gets or sets the diocese's contact name for the congregation, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact e-mail address, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact phone number, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the last day of the agreement of an Entrusted link, or null.</summary>
        public DateTime? LinkAgreementValidTo { get; set; }
    }

    /// <summary>
    /// A house of the congregation located in the parish (result 2 of dbo.usp_CongregationParishView_Get ActionId 3).
    /// </summary>
    public class CongregationParishViewHouseResult
    {
        /// <summary>Gets or sets the house identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the house name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the house type name.</summary>
        public string HouseTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the establishment date, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the house is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// A work of the congregation located in the parish (result 3 of dbo.usp_CongregationParishView_Get ActionId 3).
    /// </summary>
    public class CongregationParishViewWorkResult
    {
        /// <summary>Gets or sets the work identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the work name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the work type name.</summary>
        public string WorkTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish institution the work is, or null.</summary>
        public string? ParishInstitutionName { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the start date, or null.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the work is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The read-only congregation view of the Parish portal (dbo.usp_CongregationParishView_Get ActionId 3): the profile, the houses and the works in the parish.
    /// </summary>
    public class CongregationParishViewDetailResult
    {
        /// <summary>Gets or sets the profile.</summary>
        public CongregationParishViewProfileResult Profile { get; set; } = new();

        /// <summary>Gets or sets the live houses of the congregation located in the parish.</summary>
        public IReadOnlyList<CongregationParishViewHouseResult> Houses { get; set; } = [];

        /// <summary>Gets or sets the live works of the congregation located in the parish.</summary>
        public IReadOnlyList<CongregationParishViewWorkResult> Works { get; set; } = [];
    }

    /// <summary>
    /// One row of the Religious Serving Here tab (result 1 of dbo.usp_CongregationParishView_Get ActionId 2): a current assignment of a member to the parish, one of its
    /// institutions or a work located in it.
    /// </summary>
    public class CongregationReligiousServingResult
    {
        /// <summary>Gets or sets the assignment identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the presence of the member's congregation.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type (1 Men, 2 Women).</summary>
        public byte CongregationType { get; set; }

        /// <summary>Gets or sets the kind (2 Congregation Work, 3 Parish Institution, 4 Parish Ministry).</summary>
        public byte AssignmentKind { get; set; }

        /// <summary>Gets or sets the place: the parish, the institution or the work name.</summary>
        public string? PlaceName { get; set; }

        /// <summary>Gets or sets the role name.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role note (role Other), or null.</summary>
        public string? RoleNote { get; set; }

        /// <summary>Gets or sets a value indicating whether the assignment is temporary.</summary>
        public bool IsTemporary { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the expected end of a temporary assignment, or null.</summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>Gets or sets the derived status (1 Current, 2 Ending Soon, 3 Overdue).</summary>
        public byte AssignmentStatus { get; set; }
    }
}
