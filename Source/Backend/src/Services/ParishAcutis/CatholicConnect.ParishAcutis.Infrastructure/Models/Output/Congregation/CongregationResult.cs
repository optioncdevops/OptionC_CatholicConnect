namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Congregation
{
    /// <summary>
    /// The columns every congregation output shows: the identifier, the type, the name and the abbreviation. Never carries the stored logo file name.
    /// </summary>
    public class CongregationBaseResult
    {
        /// <summary>
        /// Gets or sets the congregation identifier (dbo.Congregation.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the type: 1 Men, 2 Women.
        /// </summary>
        public byte CongregationType { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the abbreviation, or null.
        /// </summary>
        public string? Abbreviation { get; set; }
    }

    /// <summary>
    /// One row of the congregation master list: the base columns plus the right, the active flag, the number of dioceses it is present in and whether it is in
    /// use. Mapped by Dapper from result 1 of dbo.usp_Congregation_Manage (ActionId 5).
    /// </summary>
    public class CongregationListResult: CongregationBaseResult
    {
        /// <summary>
        /// Gets or sets the canonical right: 1 Pontifical, 2 Diocesan.
        /// </summary>
        public byte CanonicalRight { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the congregation is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the number of dioceses the congregation is present in.
        /// </summary>
        public int DioceseCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a diocese or a province uses the congregation, so a delete is refused (the grid disables Delete).
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// One congregation with every column of the form, the names of its home diocese and generalate country, the logo flag and its counts. Never carries the stored
    /// logo file name. Mapped by Dapper from dbo.usp_Congregation_Manage (ActionId 4), with its own row type (backend Dapper pitfall).
    /// </summary>
    public class CongregationResult: CongregationBaseResult
    {
        /// <summary>
        /// Gets or sets the canonical right: 1 Pontifical, 2 Diocesan.
        /// </summary>
        public byte CanonicalRight { get; set; }

        /// <summary>
        /// Gets or sets the form: 1 Religious Institute, 2 Society Of Apostolic Life.
        /// </summary>
        public byte InstituteForm { get; set; }

        /// <summary>
        /// Gets or sets whether a men's congregation is clerical, or null.
        /// </summary>
        public bool? IsClerical { get; set; }

        /// <summary>
        /// Gets or sets the home diocese, or null.
        /// </summary>
        public int? HomeDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the name of the home diocese, or null.
        /// </summary>
        public string? HomeDioceseName { get; set; }

        /// <summary>
        /// Gets or sets the founder, or null.
        /// </summary>
        public string? Founder { get; set; }

        /// <summary>
        /// Gets or sets the place of foundation, or null.
        /// </summary>
        public string? FoundedPlace { get; set; }

        /// <summary>
        /// Gets or sets the founding year, or null.
        /// </summary>
        public short? FoundedYear { get; set; }

        /// <summary>
        /// Gets or sets the charism, or null.
        /// </summary>
        public string? Charism { get; set; }

        /// <summary>
        /// Gets or sets the feast day, or null.
        /// </summary>
        public string? FeastDay { get; set; }

        /// <summary>
        /// Gets or sets the address of the generalate, or null.
        /// </summary>
        public string? GeneralateAddress { get; set; }

        /// <summary>
        /// Gets or sets the city of the generalate, or null.
        /// </summary>
        public string? GeneralateCity { get; set; }

        /// <summary>
        /// Gets or sets the country of the generalate, or null.
        /// </summary>
        public int? GeneralateCountryId { get; set; }

        /// <summary>
        /// Gets or sets the name of the generalate country, or null.
        /// </summary>
        public string? GeneralateCountryName { get; set; }

        /// <summary>
        /// Gets or sets the website address, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the congregation is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the congregation has a logo (GetCongregationLogo then returns it).
        /// </summary>
        public bool HasLogo { get; set; }

        /// <summary>
        /// Gets or sets the number of dioceses the congregation is present in.
        /// </summary>
        public int DioceseCount { get; set; }

        /// <summary>
        /// Gets or sets the number of live provinces.
        /// </summary>
        public int ProvinceCount { get; set; }
    }

    /// <summary>
    /// The stored logo file name of a congregation, read by the service only to find the file (never returned to the client). Mapped by Dapper from the same row of
    /// dbo.usp_Congregation_Manage (ActionId 4).
    /// </summary>
    public class CongregationLogoFileResult
    {
        /// <summary>
        /// Gets or sets the server-chosen logo file name, or null when the congregation has no logo.
        /// </summary>
        public string? LogoFileName { get; set; }
    }

    /// <summary>
    /// One live diocese of the home diocese select.
    /// </summary>
    public class CongregationDioceseOptionResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the congregation screens: the matching active congregations (the Link To Existing picker) and the live dioceses (the home diocese select).
    /// Mapped from the two result sets of dbo.usp_Congregation_Manage (ActionId 6).
    /// </summary>
    public class CongregationOptionsResult
    {
        /// <summary>
        /// Gets or sets the matching active congregations, by name.
        /// </summary>
        public List<CongregationBaseResult> Congregations { get; set; } = [];

        /// <summary>
        /// Gets or sets the live dioceses, by name.
        /// </summary>
        public List<CongregationDioceseOptionResult> Dioceses { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add, update, delete and logo actions of dbo.usp_Congregation_Manage.
    /// </summary>
    public class CongregationSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update, delete or logo change, or a CongregationSaveStatus (0 is NotFound).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the logo file the service must remove from the file folder after the action (replaced, cleared, or of a deleted congregation), or null.
        /// </summary>
        public string? PreviousLogoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update, delete and logo actions of dbo.usp_Congregation_Manage (an add returns the new id when positive).
    /// </summary>
    public enum CongregationSaveStatus
    {
        /// <summary>A congregation of the same type and name exists.</summary>
        NameExists = -99,

        /// <summary>The home diocese does not exist or is deleted.</summary>
        InvalidHomeDiocese = -98,

        /// <summary>The generalate country does not exist or is not active.</summary>
        InvalidCountry = -97,

        /// <summary>The type cannot change while the congregation is present in a diocese or has portal accounts (script 480).</summary>
        TypeLocked = -96,

        /// <summary>A diocese, a province or an active portal account uses the congregation (script 480).</summary>
        InUse = -4,

        /// <summary>The congregation does not exist (or has no logo to clear).</summary>
        NotFound = 0,

        /// <summary>The congregation was updated, deleted or its logo changed.</summary>
        Done = 1
    }
}
